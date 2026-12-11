using System.Reflection;
using UWPHook.Core.Configuration;
using UWPHook.Presentation;

namespace UWPHook.Infrastructure;

internal sealed class AppHost : IAppHost
{
    public string Version => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "";

    public void ApplyLogLevel(AppLogLevel level) => AppLog.ApplyLevel(level);
}
