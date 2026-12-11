using CommunityToolkit.Mvvm.ComponentModel;
using UWPHook.Core.Configuration;

namespace UWPHook.Presentation.Settings;

public sealed class SettingsForm : ObservableObject
{
    private int logLevelIndex;
    private string tags = "";

    public static SettingsForm From(AppSettings settings) => new()
    {
        LogLevelIndex = (int)settings.LogLevel,
        Tags = settings.Tags,
    };

    public int LogLevelIndex { get => logLevelIndex; set => SetProperty(ref logLevelIndex, value); }
    public string Tags { get => tags; set => SetProperty(ref tags, value ?? ""); }

    public AppSettings ApplyTo(AppSettings settings) => settings with
    {
        LogLevel = Enum.IsDefined((AppLogLevel)LogLevelIndex) ? (AppLogLevel)LogLevelIndex : settings.LogLevel,
        Tags = Tags,
    };
}
