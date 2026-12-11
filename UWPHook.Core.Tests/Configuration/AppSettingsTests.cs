using UWPHook.Core.Configuration;
using Xunit;

namespace UWPHook.Core.Tests.Configuration;

public sealed class AppSettingsTests
{
    [Fact]
    public void Defaults_UseAllSteamAccountsAndLocalCollections()
    {
        Assert.True(AppSettings.Defaults.ExportSteamAccounts.IsAll);
        Assert.Equal("READY TO PLAY,XBOX", AppSettings.Defaults.Tags);
        Assert.Equal(AppLogLevel.Error, AppSettings.Defaults.LogLevel);
    }
}