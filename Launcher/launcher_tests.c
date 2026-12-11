#define SHELF_RELAY_TEST
#include "launcher.c"

#define CHECK(value) do { if (!(value)) { fprintf(stderr, "line %d: %s\n", __LINE__, #value); return 1; } } while (0)

int main(void)
{
    wchar_t family[80];
    CHECK(read_identity(L"Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", family));
    CHECK(wcscmp(family, L"Microsoft.WindowsCalculator_8wekyb3d8bbwe") == 0);
    CHECK(!read_identity(L"Microsoft.WindowsCalculator_8wekyb3d8bbwe!App!Other", family));
    CHECK(!read_identity(L"../Calculator_8wekyb3d8bbwe!App", family));
    CHECK(!read_identity(L"Calc_8wekyb3d8bbwe!", family));

    const wchar_t *options = L"Microsoft.App_8wekyb3d8bbwe!App \"bin\\Mad Game.exe\" --name \"a \\\"quoted\\\" word\"";
    CHECK(wcscmp(after_argument(after_argument(options)), L"--name \"a \\\"quoted\\\" word\"") == 0);
    CHECK(wcscmp(after_argument(after_argument(L"App_123456789ABCD!Game\t\"\"   --some-option")), L"--some-option") == 0);
    CHECK(*after_argument(after_argument(L"App_123456789ABCD!Game")) == 0);

    CHECK(inside(L"C:\\XboxGames\\Game\\", L"c:\\XboxGames\\Game\\Content\\game.exe"));
    CHECK(!inside(L"C:\\XboxGames\\Game", L"C:\\XboxGames\\Game2\\game.exe"));
    CHECK(bounded_wait(100, 900, window_probe_ms) == window_probe_ms);
    CHECK(bounded_wait(850, 900, window_probe_ms) == 50);
    CHECK(bounded_wait(900, 900, window_probe_ms) == 0);
    CHECK(bounded_wait(901, 900, poll_ms) == 0);
    LaunchCheck expired = {0};
    CHECK(!check_window(NULL, (LPARAM)&expired));
    CHECK(!check_child(NULL, (LPARAM)&expired));
    puts("Native launch parsing, path and timeout checks passed.");
    return 0;
}

