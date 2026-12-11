using System.Text.Json.Nodes;
using UWPHook.Core.Configuration;
using Xunit;

namespace UWPHook.Core.Tests.Configuration;

public sealed class SettingsStoreTests : IDisposable
{

    private readonly string folder = Path.Combine(Path.GetTempPath(), "uwphook-settings-" + Guid.NewGuid().ToString("N"));
    private string SettingsPath => Path.Combine(folder, "settings.json");

    public SettingsStoreTests() => Directory.CreateDirectory(folder);

    public void Dispose()
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    }

    private SettingsStore Store() => new(SettingsPath);

    private static readonly AppSettings Changed = new()
    {
        Tags = "XBOX,GAME PASS",
        LogLevel = AppLogLevel.Trace,
        ExportSteamAccounts = new UWPHook.Core.Steam.SteamAccountChoice(["111", "222"]),
    };

    private JsonObject SavedJson() => JsonNode.Parse(File.ReadAllText(SettingsPath))!.AsObject();

    private string[] FilesInFolder() => Directory.GetFiles(folder).Select(file => Path.GetFileName(file)).ToArray();

    [Fact]
    public void Save_ThenLoad_GivesBackTheSameSettings()
    {
        Store().Save(Changed);

        Assert.Equal(Changed, Store().Load());
    }

    // #76: the chosen Steam accounts are stored as a list of ids.
    [Fact]
    public void Save_WritesTheChosenSteamAccounts_AsAListOfIds()
    {
        Store().Save(Changed);

        Assert.Equal("[\"111\",\"222\"]", SavedJson()["exportSteamAccounts"]!.ToJsonString());
    }

    [Fact]
    public void Load_WithoutChosenSteamAccounts_UsesEveryAccount()
    {
        File.WriteAllText(SettingsPath, "{ \"seconds\": 7 }");

        Assert.True(Store().Load().ExportSteamAccounts.IsAll);
    }

    [Fact]
    public void Load_TheChosenSteamAccounts()
    {
        File.WriteAllText(SettingsPath, "{ \"exportSteamAccounts\": [\"222\", \"111\"] }");

        Assert.Equal(new[] { "111", "222" }, Store().Load().ExportSteamAccounts.AccountIds);
    }

    // R37: settings.json written by a 2.15 preview still has the removed language keys; they are ignored.
    [Fact]
    public void Load_AFileWithTheRemovedLanguageKeys_LoadsTheOtherSettings()
    {
        File.WriteAllText(SettingsPath, "{ \"changeLanguage\": true, \"targetLanguage\": \"ja-JP\", \"seconds\": 7, \"streamMode\": true }");

        Assert.Equal(AppSettings.Defaults, Store().Load());
    }

    // The upgrade path: a file with the removed keys is loaded and saved again; the keys go, the rest stays.
    [Fact]
    public void LoadThenSave_AFileWithTheRemovedLanguageKeys_DropsThemAndKeepsTheRest()
    {
        File.WriteAllText(SettingsPath, "{ \"changeLanguage\": true, \"targetLanguage\": \"ja-JP\", \"downloadSteamGridDbArtwork\": true, \"steamGridDbApiKeyProtected\": \"old-key\", \"tags\": \"XBOX\" }");

        Store().Save(Store().Load());

        var json = SavedJson();
        Assert.False(json.ContainsKey("changeLanguage"));
        Assert.False(json.ContainsKey("targetLanguage"));
        Assert.False(json.ContainsKey("steamGridDbApiKeyProtected"));
        Assert.Equal("XBOX", json["tags"]!.GetValue<string>());
    }

    [Fact]
    public void Load_WithoutAFile_GivesTheDefaults()
    {
        Assert.Equal(AppSettings.Defaults, Store().Load());
        Assert.False(Store().Exists);
    }

    [Fact]
    public void Exists_AfterASave()
    {
        Store().Save(Changed);

        Assert.True(Store().Exists);
    }

    [Fact]
    public void Save_CreatesTheFolder()
    {
        Directory.Delete(folder, recursive: true);

        Store().Save(Changed);

        Assert.True(File.Exists(SettingsPath));
    }

    [Fact]
    public void Save_WritesIndentedCamelCaseJson()
    {
        Store().Save(Changed);

        var text = File.ReadAllText(SettingsPath);
        Assert.Contains("\n", text);
        var json = SavedJson();
        Assert.Equal("trace", json["logLevel"]!.GetValue<string>());
    }

    [Fact]
    public void Load_IgnoresUnknownProperties()
    {
        File.WriteAllText(SettingsPath, """{ "seconds": 7, "someFutureSetting": { "a": [1, 2] }, "another": "x" }""");

        Assert.Equal(AppSettings.Defaults, Store().Load());
    }

    [Fact]
    public void Load_MissingProperties_TakeTheirDefaults()
    {
        File.WriteAllText(SettingsPath, """{ "streamMode": true }""");

        Assert.Equal(AppSettings.Defaults, Store().Load());
    }

    [Theory]
    [InlineData("{ this is not json")]
    [InlineData("")]
    [InlineData("[1, 2, 3]")]
    [InlineData("""{ "logLevel": "five" }""")]
    [InlineData("""{ "logLevel": "loud" }""")]
    [InlineData("""{ "tags": null }""")]
    public void Load_ACorruptFile_MovesItAside_AndGivesTheDefaults(string content)
    {
        File.WriteAllText(SettingsPath, content);

        var loaded = Store().Load();

        Assert.Equal(AppSettings.Defaults, loaded);
        Assert.False(File.Exists(SettingsPath));
        Assert.Equal(content, File.ReadAllText(SettingsPath + ".bad"));
    }

    [Fact]
    public void Load_ASecondCorruptFile_KeepsTheFirstBadFile()
    {
        File.WriteAllText(SettingsPath, "first");
        Store().Load();
        File.WriteAllText(SettingsPath, "second");

        Store().Load();

        Assert.Equal("first", File.ReadAllText(SettingsPath + ".bad"));
        var others = FilesInFolder().Where(name => name.StartsWith("settings.json.bad") && name != "settings.json.bad").ToArray();
        var other = Assert.Single(others);
        Assert.Equal("second", File.ReadAllText(Path.Combine(folder, other)));
    }

    [Fact]
    public void Load_ACorruptFile_ReportsWhereItWasMoved()
    {
        File.WriteAllText(SettingsPath, "{ broken");
        var reports = new List<(Exception Error, string? MovedTo)>();
        var store = Store();
        store.OnUnreadableFile = (error, movedTo) => reports.Add((error, movedTo));

        store.Load();

        var report = Assert.Single(reports);
        Assert.Equal(SettingsPath + ".bad", report.MovedTo);
    }

    [Fact]
    public void Save_ReplacesTheFile_AndLeavesNoTempFile()
    {
        Store().Save(AppSettings.Defaults);

        Store().Save(Changed);

        Assert.Equal(Changed, Store().Load());
        Assert.Equal(new[] { "settings.json" }, FilesInFolder());
    }

    [Fact]
    public void Save_ThatFails_LeavesNoTempFile_AndThrows()
    {
        // A folder where the file should be: the final move fails.
        Directory.CreateDirectory(SettingsPath);

        Assert.ThrowsAny<Exception>(() => Store().Save(Changed));

        Assert.Empty(FilesInFolder());
    }

    // 10b minor 6: each save writes its own temp file, so a leftover or a second process's temp file can't block it.
    [Fact]
    public void Save_IsNotBlockedBySomethingInTheWayOfAFixedTempName()
    {
        Directory.CreateDirectory(SettingsPath + ".tmp");

        Store().Save(Changed);

        Assert.Equal(Changed, Store().Load());
        Assert.Equal(new[] { "settings.json" }, FilesInFolder());
    }

    [Fact]
    public void Save_ThatFails_LeavesNoTempFileOfAnyName()
    {
        Directory.CreateDirectory(SettingsPath);

        Assert.ThrowsAny<Exception>(() => Store().Save(Changed));

        Assert.Empty(Directory.GetFiles(folder, "*.tmp"));
    }

    // 10b minor 7: the second .bad name comes from the injected clock.
    [Fact]
    public void Load_ASecondCorruptFile_IsNamedFromTheInjectedClock()
    {
        var time = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(new DateTimeOffset(2026, 1, 2, 3, 4, 5, 678, TimeSpan.Zero));
        File.WriteAllText(SettingsPath, "{ first");
        new SettingsStore(SettingsPath, time).Load();
        File.WriteAllText(SettingsPath, "{ second");

        new SettingsStore(SettingsPath, time).Load();

        Assert.Equal("{ second", File.ReadAllText(SettingsPath + ".bad-20260102-030405-678"));
    }

    [Fact]
    public void HasMovedAsideFile_OnlyAfterACorruptFileWasMovedAside()
    {
        var store = Store();
        store.Save(Changed);
        Assert.False(store.HasMovedAsideFile);

        File.WriteAllText(SettingsPath, "{ broken");
        store.Load();

        Assert.True(store.HasMovedAsideFile);
    }

    // R32: a file that exists but cannot be read (locked by another process, access denied) is not corrupt.
    [Fact]
    public void Load_AFileThatCannotBeRead_IsNotMovedAside_AndGivesTheDefaults()
    {
        Store().Save(Changed);
        var before = File.ReadAllBytes(SettingsPath);
        var reports = new List<(Exception Error, string? MovedTo)>();
        var store = Store();
        store.OnUnreadableFile = (error, movedTo) => reports.Add((error, movedTo));

        AppSettings loaded;
        using (new FileStream(SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            loaded = store.Load();

        Assert.Equal(AppSettings.Defaults, loaded);
        Assert.Equal(before, File.ReadAllBytes(SettingsPath));
        Assert.False(File.Exists(SettingsPath + ".bad"));
        Assert.True(store.Exists); // so the first-run import (only when the file is missing) does not overwrite it
        var report = Assert.Single(reports);
        Assert.Null(report.MovedTo);
        Assert.IsAssignableFrom<IOException>(report.Error);
    }

    [Fact]
    public void Load_NeverThrows_EvenWhenTheUnreadableFileHandlerThrows()
    {
        File.WriteAllText(SettingsPath, "{ broken");
        var store = Store();
        store.OnUnreadableFile = (_, _) => throw new InvalidOperationException("handler failed");

        Assert.Equal(AppSettings.Defaults, store.Load());
        Assert.True(File.Exists(SettingsPath + ".bad"));
    }

}

