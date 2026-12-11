using System.IO;
using System.Windows.Threading;
using Serilog;
using UWPHook.Core.Configuration;
using UWPHook.Core.Diagnostics;
using UWPHook.Core.Steam;
using UWPHook.Presentation;
using UWPHook.Presentation.Games;
using UWPHook.Presentation.Settings;

namespace UWPHook.Infrastructure
{
    /// <summary>
    /// The composition root: builds UWPHook's services once, by hand (no container), on the real Windows pieces
    /// (registry, steam.exe, Appx, and per-user settings).
    /// </summary>
    internal sealed class AppServices
    {
        private static readonly string AppDataFolder =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShelfRelay");

        /// <summary>
        /// How long a Steam that was asked to exit may take. Steam can be busy for a while (syncing cloud saves, a
        /// large library); giving up early would leave it closed, because it still exits a little later with nobody
        /// left to start it again. The wait ends as soon as Steam is gone, so the usual case is no slower.
        /// </summary>
        internal static readonly TimeSpan SteamExitTimeout = TimeSpan.FromSeconds(60);

        private readonly ILog _log = SerilogLog.Instance;

        public AppServices()
        {
            var oldSettings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Briano", "UWPHook", "settings.json");
            Settings = new SettingsService(NewStore(), () => LegacySettingsImport.FromJson(oldSettings)
                ?? LegacySettingsImport.From(LegacySettingsImport.DefaultBrianoFolder), _log);
        }

        public ISettingsService Settings { get; }

        /// <summary>The games list, and the Settings window it opens, with the services they share.</summary>
        public UWPHook.GamesWindow GamesWindow(Dispatcher dispatcher)
        {
            var dialogs = new WpfDialogs(dispatcher);
            var steam = new SteamLibrary(new WindowsSteamRegistry(), _log, LocalPath.DirectoryExists, LocalPath.FileExists);
            // One picker for the list and the export, so the icon a game shows is the one its shortcut gets. The list's
            // also decodes each thumbnail off the UI thread.
            var icons = new SquareIconPicker(_log);
            var backups = new ShortcutsBackupFolder(Path.Combine(AppDataFolder, "backups"), TimeProvider.System, _log);
            var shortcutIcons = new IconPersister(Path.Combine(AppDataFolder, "icons"), icons, _log);
            // One restarter for both, so an export and a removal never stop, write and start Steam at the same time.
            var restarter = NewSteamRestarter(steam);
            var exporter = new ShortcutExporter(steam, restarter, backups, shortcutIcons, new CloudStorageCollections(backups, TimeProvider.System, _log), _log);
            var remover = new ShortcutRemover(steam, restarter, backups, _log);

            var catalog = new KnownAppsCatalog(new PackageManagerCatalog(new WindowsPackageLocations(WindowsOsVersion.Capabilities)));
            var listIcons = new ThumbnailingIconPicker(icons, IconThumbnails.Shared);
            var games = new GamesViewModel(catalog, listIcons, exporter, Settings, dialogs, _log, FindLauncher);
            return new UWPHook.GamesWindow(games, () => new SettingsWindow(new SettingsViewModel(Settings, steam, remover, dialogs, new AppHost(), _log)));
        }

        private static string FindLauncher()
        {
            var path = Path.Combine(AppContext.BaseDirectory, UwpHookShortcut.RelayExeFileName);
            return File.Exists(path) ? path : throw new FileNotFoundException(
                "ShelfRelay.Launch.exe is missing. Extract the complete portable package and keep both executables together.", path);
        }

        /// <summary>
        /// Stops and starts the Steam the locator found. Steam may write its own copy of shortcuts.vdf when it
        /// exits, so shortcuts are written while it is closed (stop, write, start), never before a restart.
        /// </summary>
        private static SteamRestarter NewSteamRestarter(ISteamLocator steam) =>
            new SteamRestarter(new WindowsSteamProcess(steam), TimeProvider.System,
                timeout: SteamExitTimeout, poll: TimeSpan.FromMilliseconds(500));

        private static SettingsStore NewStore() =>
            new SettingsStore(Path.Combine(AppDataFolder, "settings.json"))
            {
                OnUnreadableFile = (e, movedTo) =>
                {
                    if (movedTo is null)
                        Log.Error(e, "settings.json could not be read, so the defaults are used for now; the file was left as it is");
                    else
                        Log.Error(e, "settings.json is damaged, so the defaults are used; it was moved to {MovedTo}", movedTo);
                },
            };
    }
}
