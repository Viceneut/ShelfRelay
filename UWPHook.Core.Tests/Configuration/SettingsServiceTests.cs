using UWPHook.Core.Configuration;
using UWPHook.Core.Diagnostics;
using UWPHook.Core.Tests.Diagnostics;
using Xunit;

namespace UWPHook.Core.Tests.Configuration;

// The load-once / import-once logic that used to be in the static UserSettings (10b minors 3 and 5).
public sealed class SettingsServiceTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "uwphook-service-" + Guid.NewGuid().ToString("N"));
    private readonly RecordingLog log = new();
    private int imports;

    public SettingsServiceTests() => Directory.CreateDirectory(folder);

    public void Dispose()
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    }

    private string SettingsPath => Path.Combine(folder, "settings.json");

    private static readonly AppSettings From214 = AppSettings.Defaults with { Tags = "FROM 2.14", LogLevel = AppLogLevel.Trace };

    private static readonly AppSettings Saved = AppSettings.Defaults with { Tags = "SAVED", LogLevel = AppLogLevel.Debug };

    private SettingsStore Store() => new(SettingsPath);

    private SettingsService Service(SettingsStore? store = null, AppSettings? legacy = null) =>
        new(store ?? Store(), () =>
        {
            imports++;
            return legacy;
        }, log);

    private SettingsService ServiceWith214() => Service(legacy: From214);

    [Fact]
    public void WithoutAFile_ImportsTheEarlierSettings_AndSavesThem()
    {
        var current = ServiceWith214().Current;

        Assert.Equal(From214, current);
        Assert.Equal(From214, Store().Load());
        Assert.Equal(1, imports);
    }

    [Fact]
    public void WithoutAFile_AndNothingToImport_StartsFromTheDefaults_AndSavesThem()
    {
        Assert.Equal(AppSettings.Defaults, Service().Current);
        Assert.True(Store().Exists);
    }

    [Fact]
    public void WithAFile_DoesNotImport()
    {
        Store().Save(Saved);

        Assert.Equal(Saved, ServiceWith214().Current);
        Assert.Equal(0, imports);
    }

    [Fact]
    public void Current_LoadsAndImportsOnlyOnce()
    {
        var service = ServiceWith214();
        var first = service.Current;
        Store().Save(Saved); // changed behind its back: the service keeps what it loaded

        Assert.Equal(first, service.Current);
        Assert.Equal(1, imports);
    }

    [Fact]
    public void ThenAnotherStart_DoesNotImportAgain()
    {
        _ = ServiceWith214().Current;

        _ = ServiceWith214().Current;

        Assert.Equal(1, imports);
    }

    [Fact]
    public void WhenSavingTheImportFails_TheImportIsStillUsed_AndTriedAgainNextStart()
    {
        // A folder where the file should be: saving fails, and the file still does not "exist".
        Directory.CreateDirectory(SettingsPath);

        Assert.Equal(From214, ServiceWith214().Current);
        Assert.Single(log.At(LogLevel.Error));

        _ = ServiceWith214().Current;
        Assert.Equal(2, imports);
    }

    // 10b minor 3: a corrupt file found by a Steam launch (which never saves) is moved to .bad; the next start
    // must not bring back the stale 2.14 settings.
    [Fact]
    public void AfterACorruptFileWasMovedAside_TheNextStartDoesNotImport_ButStartsFromTheDefaults_AndSaves()
    {
        File.WriteAllText(SettingsPath, "{ broken");
        Assert.Equal(AppSettings.Defaults, ServiceWith214().Current); // the launch process
        Assert.True(File.Exists(SettingsPath + ".bad"));
        Assert.False(File.Exists(SettingsPath));

        var nextStart = ServiceWith214().Current;

        Assert.Equal(AppSettings.Defaults, nextStart);
        Assert.Equal(0, imports);
        Assert.True(Store().Exists);
        Assert.Contains(log.Entries, entry => entry.Level == LogLevel.Warning);
    }

    [Fact]
    public void AnyMovedAsideCopy_StopsTheImport()
    {
        File.WriteAllText(SettingsPath + ".bad-20260102-030405-678", "{ broken");

        Assert.Equal(AppSettings.Defaults, ServiceWith214().Current);
        Assert.Equal(0, imports);
    }

    [Fact]
    public void Update_SavesTheChange_AndKeepsIt()
    {
        var service = Service();

        service.Update(settings => settings with { Tags = "CHANGED" });

        Assert.Equal("CHANGED", service.Current.Tags);
        Assert.Equal("CHANGED", Store().Load().Tags);
    }

    [Fact]
    public void Update_ThatCannotBeSaved_Throws_AndKeepsTheOldSettings()
    {
        // A lock on the destination makes saving fail.
        var service = Service();
        var before = service.Current;

        using (File.Open(SettingsPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var error = Record.Exception(() => service.Update(settings => settings with { Tags = "NEW" }));
            Assert.True(error is IOException or UnauthorizedAccessException, $"Expected a file access error, got {error}");
        }

        Assert.Equal(before, service.Current);
        Assert.Equal(before, Store().Load());
    }

    [Fact]
    public void Update_BeforeAnyRead_StartsFromTheImport()
    {
        var service = ServiceWith214();

        service.Update(settings => settings with { Tags = "EDITED" });

        Assert.Equal(From214 with { Tags = "EDITED" }, service.Current);
        Assert.Equal(1, imports);
    }

}

