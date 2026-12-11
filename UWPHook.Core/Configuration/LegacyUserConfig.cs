using System.Globalization;
using UWPHook.Core.Catalog;

namespace UWPHook.Core.Configuration;

public static class LegacyUserConfig
{
    public static AppSettings? TryParse(string xml)
    {
        var root = SafeXml.TryParseRoot(xml, "configuration");
        if (root is null) return null;

        var fields = root.Children("userSettings").Children("UWPHook.Properties.Settings").Children("setting");
        string? Value(string name) => fields.LastOrDefault(field => field.AttributeValue("name") == name)
            ?.Children("value").FirstOrDefault()?.Value;

        int.TryParse(Value("SelectedLogLevel"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var index);
        return new AppSettings
        {
            Tags = Value("Tags") ?? AppSettings.Defaults.Tags,
            LogLevel = index switch { 1 => AppLogLevel.Debug, 2 => AppLogLevel.Trace, _ => AppLogLevel.Error },
        };
    }
}
