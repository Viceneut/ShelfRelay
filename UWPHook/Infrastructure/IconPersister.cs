using System.IO;
using System.Security.Cryptography;
using System.Text;
using UWPHook.Core.Artwork;
using UWPHook.Core.Diagnostics;
using UWPHook.Core.Steam;

namespace UWPHook.Infrastructure;

/// <summary>Copies Windows app icons to a stable local path so package updates do not break Steam's icons.</summary>
internal sealed class IconPersister(string iconsFolder, IIconPicker icons, ILog log) : IShortcutIcons
{
    public string IconFor(ExportApp app)
    {
        var source = app.Icon;
        try
        {
            if (!LocalPath.FileExists(source)) source = icons.Pick(app.IconFolder);
            if (source is null || !LocalPath.FileExists(source)) return "";

            var extension = Path.GetExtension(source);
            var key = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(app.Aumid.ToUpperInvariant())));
            var destination = Path.Combine(iconsFolder, key + extension);
            Directory.CreateDirectory(iconsFolder);
            var staging = $"{destination}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.Copy(source, staging);
                File.Move(staging, destination, overwrite: true);
            }
            finally
            {
                try { File.Delete(staging); }
                catch (IOException e) { log.Debug("Unable to remove the icon staging file: {Message}", e.Message); }
                catch (UnauthorizedAccessException e) { log.Debug("Unable to remove the icon staging file: {Message}", e.Message); }
            }

            return destination;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Warning(e, "Could not copy the icon for {App}", app.Name);
            return source ?? "";
        }
    }
}
