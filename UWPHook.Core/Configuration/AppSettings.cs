using UWPHook.Core.Steam;

namespace UWPHook.Core.Configuration;

public sealed record AppSettings
{
    public static AppSettings Defaults { get; } = new();

    public string Tags { get; init; } = "READY TO PLAY,XBOX";
    public AppLogLevel LogLevel { get; init; } = AppLogLevel.Error;
    public SteamAccountChoice ExportSteamAccounts { get; init; } = SteamAccountChoice.All;
}
