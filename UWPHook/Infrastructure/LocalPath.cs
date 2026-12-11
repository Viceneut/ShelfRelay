using System.IO;

namespace UWPHook.Infrastructure;

internal static class LocalPath
{
    public static bool IsLocal(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)) return false;
        var root = Path.GetPathRoot(path);
        // Reject UNC and device namespaces before an existence check could reach a remote share.
        if (root is not { Length: 3 } || !char.IsAsciiLetter(root[0]) || root[1] != ':') return false;
        return new DriveInfo(root).DriveType is DriveType.Fixed or DriveType.Removable or DriveType.Ram or DriveType.CDRom;
    }

    public static bool FileExists(string? path) => IsLocal(path) && File.Exists(path);

    public static bool DirectoryExists(string? path) => IsLocal(path) && Directory.Exists(path);
}
