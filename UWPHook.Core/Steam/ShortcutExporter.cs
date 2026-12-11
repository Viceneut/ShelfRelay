using UWPHook.Core.Diagnostics;

namespace UWPHook.Core.Steam;

/// <summary>
/// Exports the selected apps to every Steam account. Everything that can stop the export (nothing selected,
/// no Steam, no account, missing launcher) is checked before Steam is touched. If the user lets ShelfRelay
/// close a running Steam, each account's shortcuts.vdf is backed up, merged and saved while Steam is closed.
/// The Steam client no longer reads a shortcut's tags, so in that same
/// window the shortcuts are also added to the account's collections named after the tags.
/// </summary>
public sealed class ShortcutExporter(
    ISteamLocator steam,
    SteamRestarter restarter,
    ShortcutsBackupFolder backups,
    IShortcutIcons icons,
    ISteamCollections collections,
    ILog log) : IShortcutExporter
{
    /// <summary>What happened to the selected shortcuts and Steam accounts.</summary>
    public async Task<ExportSummary> ExportAsync(ExportRequest request, CancellationToken ct = default)
    {
        var apps = request.UniqueApps;
        if (apps.Count == 0) return ExportSummary.NothingSelected();

        var installFolder = steam.InstallFolder();
        if (installFolder is null)
        {
            log.Warning("Steam was not found in the registry (HKCU SteamPath, HKLM InstallPath); nothing was exported");
            return ExportSummary.SteamNotFound();
        }

        var users = request.Accounts.ApplyLogged(steam.Users(installFolder), log);
        if (users.Count == 0)
        {
            log.Warning("No Steam account folder in {SteamFolder}\\userdata; nothing was exported", installFolder);
            return ExportSummary.NoSteamUsers();
        }

        ct.ThrowIfCancellationRequested();
        // Each icon is persisted once. A missing launcher must be caught before asking Steam to stop.
        var tags = request.Tags;
        var exe = request.FindUwpHookExe();
        var wanted = apps
            .Select(app => ShortcutSpec.ForApp(app.Name, app.Aumid, app.Executable, exe, IconOf(app), tags)
                with { RenameExisting = app.RenameExisting })
            .ToList();

        var folders = users.Select(user => user.FolderIn(installFolder)).ToList();
        AccountWrites? writes = null;
        var stopped = await restarter.WhileStoppedAsync(() =>
        {
            writes = WriteEveryAccount(folders, wanted, tags);
            return Task.CompletedTask;
        }, request.MayCloseSteam, ct).ConfigureAwait(false);

        if (stopped.LeftSteamRunning())
        {
            log.Warning("Steam is still running ({Outcome}); nothing was exported", stopped);
            return ExportSummary.SteamNotStopped(stopped);
        }

        // Not running or stopped: the write ran.
        return ExportSummary.ForUsers(writes!.Written, writes.Failed, stopped)
            .WithCollectionsSkipped(writes.CollectionsSkipped)
            .WithoutCollections(writes.CollectionsMissing);
    }

    /// <summary>
    /// The app's icon path, or none when it can't be picked (a logo folder that can't be read, say): an icon is
    /// optional like the rest of the artwork, so that app is exported without one instead of stopping the export.
    /// </summary>
    private string IconOf(ExportApp app)
    {
        try
        {
            return icons.IconFor(app);
        }
        catch (Exception e)
        {
            log.Warning(e, "Could not pick an icon for {App}; it is exported without one", app.Name);
            return "";
        }
    }

    private sealed record AccountWrites(
        int Written,
        int Failed,
        IReadOnlyList<string> CollectionsSkipped,
        IReadOnlyList<string> CollectionsMissing);

    /// <summary>
    /// Writes the shortcuts to each account, then, for the ones that were written, adds them to the collections
    /// named after the tags.
    /// </summary>
    private AccountWrites WriteEveryAccount(
        IReadOnlyList<string> folders, IReadOnlyList<ShortcutSpec> wanted, IReadOnlyList<string> tags)
    {
        var gridIdsByFolder = new List<(string Folder, IReadOnlyDictionary<string, uint> GridIds)>();
        foreach (var folder in folders)
        {
            try
            {
                // Update UWPHook's own shortcuts in place (keeping their appid), never touch anyone else's.
                // A shortcuts.vdf that can't be read throws here and is left as it is.
                var merge = new SteamUserShortcuts(folder, backups, log).Export(wanted);
                gridIdsByFolder.Add((folder, GridIdsByAumid(merge)));
            }
            catch (Exception e)
            {
                // Counted in the summary, which points to the log
                log.Error(e, "Exporting your games to {User} failed", folder);
            }
        }

        var collectionOutcomes = gridIdsByFolder
            .Select(account => (
                User: Path.GetFileName(account.Folder),
                Outcome: AddToCollections(account.Folder, tags, account.GridIds)))
            .ToList();

        return new AccountWrites(
            gridIdsByFolder.Count,
            folders.Count - gridIdsByFolder.Count,
            UsersWith(CollectionsOutcome.Skipped),
            UsersWith(CollectionsOutcome.NotFound));

        List<string> UsersWith(CollectionsOutcome outcome) =>
            [.. collectionOutcomes.Where(account => account.Outcome == outcome).Select(account => account.User)];
    }

    /// <summary>
    /// The collections promise not to throw. Should they anyway, the shortcuts are already written: the account is
    /// reported as skipped, and the export goes on to the other accounts and to starting Steam again.
    /// </summary>
    private CollectionsOutcome AddToCollections(string folder, IReadOnlyList<string> tags, IReadOnlyDictionary<string, uint> gridIds)
    {
        try
        {
            return collections.AddShortcuts(folder, tags, [.. gridIds.Values]);
        }
        catch (Exception e)
        {
            log.Error(e, "Could not add the shortcuts of {User} to its Steam collections", folder);
            return CollectionsOutcome.Skipped;
        }
    }

    /// <summary>The grid id (unsigned appid) of every shortcut UWPHook wrote, by AUMID.</summary>
    private static Dictionary<string, uint> GridIdsByAumid(MergeResult merge)
    {
        var gridIds = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        foreach (var merged in merge.Shortcuts.Where(merged => merged.Spec is not null))
        {
            gridIds[merged.Spec!.Aumid] = unchecked((uint)merged.AppId);
        }

        return gridIds;
    }
}
