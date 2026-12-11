using System.IO;
using UWPHook.Core.Catalog;

namespace UWPHook.Infrastructure
{
    /// <summary>Text files on disk.</summary>
    internal sealed class DiskTextFiles : ITextFiles
    {
        public static readonly DiskTextFiles Instance = new();

        public bool Exists(string path) => LocalPath.FileExists(path);

        public Task<string> ReadAllTextAsync(string path, CancellationToken ct) =>
            LocalPath.IsLocal(path) ? File.ReadAllTextAsync(path, ct)
                : throw new IOException("Install paths must be on a local drive.");
    }
}
