using UWPHook.Core.Configuration;
using Xunit;

namespace UWPHook.Core.Tests.Configuration;

// 2.14 kept its settings in .NET's user.config (Properties.Settings). 2.15 reads that XML once.
public class LegacyUserConfigTests
{
    private static string Fixture() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Configuration", "Fixtures", "user.config"));

    private static string UserConfig(string settings) => $"""
        <?xml version="1.0" encoding="utf-8"?>
        <configuration>
            <userSettings>
                <UWPHook.Properties.Settings>
                    {settings}
                </UWPHook.Properties.Settings>
            </userSettings>
        </configuration>
        """;

    private static string Setting(string name, string value) =>
        $"""<setting name="{name}" serializeAs="String"><value>{value}</value></setting>""";

    private static AppSettings Parse(string xml) => Assert.IsType<AppSettings>(LegacyUserConfig.TryParse(xml));

    [Fact]
    public void TryParse_A214UserConfig_KeepsSupportedSettings()
    {
        // The fixture also has 2.14's ChangeLanguage/TargetLanguage, which 2.15 no longer reads (R37).
        var expected = new AppSettings
        {
            Tags = "XBOX,GAME PASS",
            LogLevel = AppLogLevel.Debug,
        };

        Assert.Equal(expected, Parse(Fixture()));
    }

    // R37: the language override was removed, so its 2.14 settings are not imported.
    [Fact]
    public void TryParse_IgnoresTheRemovedLanguageSettings() =>
        Assert.Equal(AppSettings.Defaults,
            Parse(UserConfig(Setting("ChangeLanguage", "True") + Setting("TargetLanguage", "ja-JP"))));

    [Fact]
    public void TryParse_NoSettings_GivesTheDefaults() =>
        Assert.Equal(AppSettings.Defaults, Parse(UserConfig("")));

    [Fact]
    public void TryParse_OnlySomeSettings_GivesDefaultsForTheRest() =>
        Assert.Equal(AppSettings.Defaults with { Tags = "XBOX" },
            Parse(UserConfig(Setting("Tags", "XBOX") + Setting("Seconds", "9"))));

    [Fact]
    public void TryParse_AnEmptyValue_IsAnEmptyText() =>
        Assert.Equal("", Parse(UserConfig("""<setting name="Tags" serializeAs="String"><value /></setting>""")).Tags);

    [Fact]
    public void TryParse_ValuesThatAreNotValid_GiveTheDefaults() =>
        Assert.Equal(AppSettings.Defaults,
            Parse(UserConfig(Setting("StreamMode", "maybe") + Setting("Seconds", "five") + Setting("SelectedLogLevel", "x"))));

    [Theory]
    [InlineData("0", AppLogLevel.Error)]
    [InlineData("1", AppLogLevel.Debug)]
    [InlineData("2", AppLogLevel.Trace)]
    [InlineData("7", AppLogLevel.Error)]
    public void TryParse_TheLogLevelIndex(string index, AppLogLevel level) =>
        Assert.Equal(level, Parse(UserConfig(Setting("SelectedLogLevel", index))).LogLevel);

    [Theory]
    [InlineData("")]
    [InlineData("not xml at all")]
    [InlineData("<configuration><unclosed></configuration>")]
    [InlineData("<somethingElse />")]
    public void TryParse_SomethingThatIsNotAUserConfig_IsNull(string xml) =>
        Assert.Null(LegacyUserConfig.TryParse(xml));

    [Fact]
    public void TryParse_AUserConfigWithoutUwpHookSettings_GivesTheDefaults() =>
        Assert.Equal(AppSettings.Defaults, LegacyUserConfig.TryParse("<configuration><userSettings /></configuration>"));

}

