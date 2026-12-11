#define COBJMACROS
#include <windows.h>
#include <appmodel.h>
#include <dwmapi.h>
#include <shellapi.h>
#include <shobjidl.h>
#include <stdbool.h>
#include <stdio.h>
#include <wchar.h>

enum { poll_ms = 125, window_probe_ms = 100, activation_timeout_ms = 20000, launch_timeout_ms = 35000, path_limit = 32768 };
static const wchar_t title[] = L"ShelfRelay";
static const GUID activation_class = {0x45ba127d, 0x10a8, 0x46ea, {0x8a,0xb7,0x56,0xea,0x90,0x78,0x94,0x3c}};
static const GUID activation_interface = {0x2e941141, 0x7f97, 0x4756, {0xba,0x1d,0x9d,0xec,0xde,0x89,0x4a,0x3d}};

typedef struct {
    const wchar_t *aumid;
    const wchar_t *arguments;
    DWORD pid;
    HRESULT result;
} Activation;

typedef struct {
    DWORD pid;
    ULONGLONG deadline;
    const wchar_t *aumid;
    const wchar_t *expected_image;
    wchar_t family[80];
    wchar_t install_path[path_limit];
    wchar_t effective_path[path_limit];
    wchar_t image[path_limit];
    HWND ready_window;
} LaunchCheck;

static Activation activation;
static LaunchCheck check;

static DWORD bounded_wait(ULONGLONG now, ULONGLONG deadline, DWORD limit)
{
    if (now >= deadline) return 0;
    ULONGLONG remaining = deadline - now;
    return remaining < limit ? (DWORD)remaining : limit;
}

static bool is_alnum(wchar_t c)
{
    return (c >= L'0' && c <= L'9') || (c >= L'A' && c <= L'Z') || (c >= L'a' && c <= L'z');
}

static bool read_identity(const wchar_t *aumid, wchar_t family[80])
{
    const wchar_t *bang = wcschr(aumid, L'!');
    if (!bang || !bang[1] || bang - aumid < 15 || bang - aumid >= 80 || wcslen(bang + 1) > 64)
        return false;
    const wchar_t *separator = bang - 14;
    if (*separator != L'_') return false;
    for (const wchar_t *p = aumid; p < separator; ++p)
        if (!is_alnum(*p) && *p != L'.' && *p != L'-') return false;
    for (const wchar_t *p = separator + 1; p < bang; ++p)
        if (!is_alnum(*p)) return false;
    for (const wchar_t *p = bang + 1; *p; ++p)
        if (!is_alnum(*p) && *p != L'.' && *p != L'-' && *p != L'_') return false;

    size_t length = (size_t)(bang - aumid);
    wmemcpy(family, aumid, length);
    family[length] = L'\0';
    return true;
}

static const wchar_t *skip_spaces(const wchar_t *value)
{
    while (*value == L' ' || *value == L'\t') ++value;
    return value;
}

/* Finds the end of one Windows argument while preserving the raw text of later arguments. */
static const wchar_t *after_argument(const wchar_t *argument)
{
    bool quoted = false;
    unsigned slashes = 0;
    const wchar_t *p = skip_spaces(argument);
    for (; *p; ++p) {
        if (!quoted && (*p == L' ' || *p == L'\t')) break;
        if (*p == L'"' && slashes % 2 == 0) {
            if (quoted && p[1] == L'"') ++p;
            else quoted = !quoted;
        }
        slashes = *p == L'\\' ? slashes + 1 : 0;
    }
    return skip_spaces(p);
}

static const wchar_t *file_name(const wchar_t *path)
{
    const wchar_t *name = path;
    for (const wchar_t *p = path; *p; ++p)
        if (*p == L'\\' || *p == L'/') name = p + 1;
    return name;
}

static DWORD WINAPI activate_app(void *data)
{
    Activation *request = data;
    request->result = CoInitializeEx(NULL, COINIT_APARTMENTTHREADED);
    if (FAILED(request->result)) return 0;
    IApplicationActivationManager *manager = NULL;
    request->result = CoCreateInstance(&activation_class, NULL, CLSCTX_LOCAL_SERVER,
                                     &activation_interface, (void **)&manager);
    if (SUCCEEDED(request->result)) {
        CoAllowSetForegroundWindow((IUnknown *)manager, NULL);
        request->result = IApplicationActivationManager_ActivateApplication(
            manager, request->aumid, request->arguments, AO_NOERRORUI, &request->pid);
        IApplicationActivationManager_Release(manager);
    }
    CoUninitialize();
    return 0;
}

static bool inside(const wchar_t *directory, const wchar_t *path)
{
    size_t length = wcslen(directory);
    if (!length) return false;
    while (length > 1 && directory[length - 1] == L'\\') --length;
    return _wcsnicmp(directory, path, length) == 0 && path[length] == L'\\';
}

static void read_package_paths(LaunchCheck *target)
{
    HANDLE process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, FALSE, target->pid);
    wchar_t package[128];
    UINT32 length;
    bool have_package = false;
    if (process) {
        wchar_t family[80];
        length = ARRAYSIZE(family);
        if (GetPackageFamilyName(process, &length, family) == ERROR_SUCCESS &&
            _wcsicmp(family, target->family) == 0) {
            length = ARRAYSIZE(package);
            have_package = GetPackageFullName(process, &length, package) == ERROR_SUCCESS;
        }
        CloseHandle(process);
    }

    /* A short-lived or unpackaged activation process may disappear before its identity can be queried. */
    wchar_t registered_names[1024];
    PWSTR names[8];
    const wchar_t *full_name = package;
    if (!have_package) {
        UINT32 count = ARRAYSIZE(names);
        length = ARRAYSIZE(registered_names);
        if (FindPackagesByPackageFamily(target->family, PACKAGE_FILTER_HEAD, &count, names, &length,
                                      registered_names, NULL) != ERROR_SUCCESS || !count)
            return;
        full_name = names[0];
    }
    length = ARRAYSIZE(target->install_path);
    if (GetPackagePathByFullName(full_name, &length, target->install_path) != ERROR_SUCCESS)
        target->install_path[0] = L'\0';

    /* Windows 10 2004+ can report the effective folder used by moddable Xbox games. */
    typedef LONG (WINAPI *PackagePathByFullName2)(PCWSTR, PackagePathType, UINT32 *, PWSTR);
    PackagePathByFullName2 effective = (PackagePathByFullName2)GetProcAddress(
        GetModuleHandleW(L"kernelbase.dll"), "GetPackagePathByFullName2");
    length = ARRAYSIZE(target->effective_path);
    if (!effective || effective(full_name, PackagePathType_Effective, &length, target->effective_path) != ERROR_SUCCESS)
        target->effective_path[0] = L'\0';
}

static bool matches_process(DWORD pid, LaunchCheck *target)
{
    if (!pid) return false;
    HANDLE process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, FALSE, pid);
    if (!process) return false;

    wchar_t aumid[160];
    UINT32 length = ARRAYSIZE(aumid);
    bool exact_app = GetApplicationUserModelId(process, &length, aumid) == ERROR_SUCCESS
                  && _wcsicmp(aumid, target->aumid) == 0;

    wchar_t family[80];
    length = ARRAYSIZE(family);
    bool same_package = GetPackageFamilyName(process, &length, family) == ERROR_SUCCESS
                     && _wcsicmp(family, target->family) == 0;

    DWORD image_length = ARRAYSIZE(target->image);
    bool read_image = QueryFullProcessImageNameW(process, 0, target->image, &image_length);
    CloseHandle(process);

    bool expected = target->expected_image[0] != L'\0';
    bool same_image = expected && read_image && _wcsicmp(file_name(target->image), target->expected_image) == 0;
    /* Prefer the executable declared by the package. This avoids treating a distinct game bootstrapper as ready. */
    if (same_image && (pid == target->pid || same_package || inside(target->install_path, target->image) ||
                      inside(target->effective_path, target->image))) return true;

    if (expected && read_image && _wcsicmp(file_name(target->image), L"GameLaunchHelper.exe") == 0)
        return false;

    /* Some packaged apps share a Windows host executable; exact app identity is sufficient for those. */
    return exact_app || (pid == target->pid && !expected);
}

static BOOL CALLBACK check_child(HWND window, LPARAM context)
{
    LaunchCheck *target = (LaunchCheck *)context;
    if (GetTickCount64() >= target->deadline) return FALSE;
    if (!IsWindowVisible(window)) return TRUE;
    DWORD pid = 0;
    GetWindowThreadProcessId(window, &pid);
    if (matches_process(pid, target)) {
        DWORD timeout = bounded_wait(GetTickCount64(), target->deadline, window_probe_ms);
        if (!timeout) return FALSE;
        DWORD_PTR result = 0;
        if (SendMessageTimeoutW(window, WM_NULL, 0, 0, SMTO_ABORTIFHUNG | SMTO_BLOCK, timeout, &result)) {
            target->ready_window = window;
            return FALSE;
        }
    }
    return TRUE;
}

static BOOL CALLBACK check_window(HWND window, LPARAM context)
{
    LaunchCheck *target = (LaunchCheck *)context;
    if (GetTickCount64() >= target->deadline) return FALSE;
    if (!IsWindowVisible(window)) return TRUE;
    DWORD cloaked = 0;
    if (SUCCEEDED(DwmGetWindowAttribute(window, DWMWA_CLOAKED, &cloaked, sizeof(cloaked))) && cloaked)
        return TRUE;

    if (!check_child(window, context)) return FALSE;
    EnumChildWindows(window, check_child, context);
    return target->ready_window == NULL && GetTickCount64() < target->deadline;
}

static int fail(const wchar_t *message, int code)
{
    MessageBoxW(NULL, message, title, MB_OK | MB_ICONERROR | MB_SETFOREGROUND);
    return code;
}

#ifndef SHELF_RELAY_TEST
int WINAPI wWinMain(HINSTANCE instance, HINSTANCE previous, PWSTR command, int show)
{
    (void)instance;
    (void)previous;
    (void)show;

    int argc = 0;
    wchar_t **argv = CommandLineToArgvW(GetCommandLineW(), &argc);
    if (!argv || argc < 2 || !read_identity(argv[1], check.family)) {
        if (argv) LocalFree(argv);
        return fail(L"Open ShelfRelay.exe and re-export this Steam shortcut. Its Windows app ID is missing or invalid.", 2);
    }

    activation.aumid = check.aumid = argv[1];
    activation.arguments = after_argument(after_argument(command));
    check.expected_image = argc >= 3 ? file_name(argv[2]) : L"";

    check.deadline = GetTickCount64() + launch_timeout_ms;
    HANDLE worker = CreateThread(NULL, 0, activate_app, &activation, 0, NULL);
    if (!worker) {
        LocalFree(argv);
        return fail(L"Windows could not start the launcher. Try opening the app from the Start menu.", 3);
    }
    DWORD waited = WaitForSingleObject(worker, activation_timeout_ms);
    CloseHandle(worker);
    if (waited != WAIT_OBJECT_0)
        return fail(L"Windows did not answer the launch request in time. Try opening the app from the Start menu.", 3);

    if (FAILED(activation.result) || !activation.pid) {
        wchar_t message[360];
        swprintf(message, ARRAYSIZE(message), L"Windows could not open this app (0x%08lX).\n\n%ls\n\n"
                 L"Check that the app is installed and opens from the Start menu, then re-export the shortcut.",
                 (unsigned long)activation.result, activation.aumid);
        LocalFree(argv);
        return fail(message, 3);
    }

    check.pid = activation.pid;
    read_package_paths(&check);
    HWND last_window = NULL;
    while (GetTickCount64() < check.deadline) {
        check.ready_window = NULL;
        EnumWindows(check_window, (LPARAM)&check);
        /* Require the same responsive window on consecutive polls, so transient windows do not end the check. */
        if (check.ready_window && check.ready_window == last_window && GetTickCount64() < check.deadline) {
            LocalFree(argv);
            return 0;
        }
        last_window = check.ready_window;
        DWORD wait = bounded_wait(GetTickCount64(), check.deadline, poll_ms);
        if (wait) Sleep(wait);
    }

    LocalFree(argv);
    return fail(L"Windows accepted the launch, but ShelfRelay could not verify an app window within 35 seconds."
                L"\n\nTry opening the app from the Start menu or re-exporting this shortcut.", 4);
}
#endif

