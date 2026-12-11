using System.Text.RegularExpressions;

namespace UWPHook.Core.Steam;

/// <summary>Recognizes ShelfRelay shortcuts and the UWPHook shortcuts they can replace in place.</summary>
public static partial class UwpHookShortcut
{
    public const string ExeFileName = "UWPHook.exe";
    public const string RelayExeFileName = "ShelfRelay.Launch.exe";

    public static bool IsUwpHookExe(string exe) =>
        string.Equals(ShortcutPaths.FileName(ShortcutPaths.Unquote(exe)), ExeFileName, StringComparison.OrdinalIgnoreCase);

    public static string AumidOf(string launchOptions)
    {
        var start = launchOptions.AsSpan().TrimStart();
        return ShortcutPaths.Unquote(start[..ArgumentLength(start)].ToString());
    }

    internal static string UserArgumentsOf(string launchOptions)
    {
        var start = launchOptions.AsSpan().TrimStart();
        var executable = start[ArgumentLength(start)..].TrimStart();
        return executable[ArgumentLength(executable)..].TrimStart().ToString();
    }

    private static int ArgumentLength(ReadOnlySpan<char> text)
    {
        var quoted = false;
        var slashes = 0;
        var i = 0;
        for (; i < text.Length; i++)
        {
            var ch = text[i];
            if (!quoted && char.IsWhiteSpace(ch)) break;
            if (ch == '"' && slashes % 2 == 0)
            {
                if (quoted && i + 1 < text.Length && text[i + 1] == '"') i++;
                else quoted = !quoted;
            }
            slashes = ch == '\\' ? slashes + 1 : 0;
        }
        return i;
    }

    public static string? CreatedAumidOf(ExistingShortcut shortcut)
    {
        var exe = ShortcutPaths.FileName(ShortcutPaths.Unquote(shortcut.Exe));
        if (!exe.Equals(ExeFileName, StringComparison.OrdinalIgnoreCase) &&
            !exe.Equals(RelayExeFileName, StringComparison.OrdinalIgnoreCase)) return null;

        var aumid = AumidOf(shortcut.LaunchOptions);
        return AppUserModelId().IsMatch(aumid) ? aumid : null;
    }

    public static bool IsCreatedByUwpHook(ExistingShortcut shortcut) => CreatedAumidOf(shortcut) is not null;

    [GeneratedRegex(@"\A[A-Za-z0-9.-]+_[A-Za-z0-9]+![A-Za-z0-9_.-]+\z", RegexOptions.NonBacktracking)]
    private static partial Regex AppUserModelId();
}
