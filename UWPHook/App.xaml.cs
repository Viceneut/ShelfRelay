using System.Windows;
using System.Windows.Threading;
using UWPHook.Infrastructure;

namespace UWPHook;

/// <summary>The library runs when opened manually. Steam calls the separate native helper.</summary>
public partial class App : Application
{
    private const string UnexpectedError = "ShelfRelay ran into an unexpected error.";

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        try
        {
            base.OnStartup(e);
            var services = new AppServices();
            AppLog.Configure(() => services.Settings.Current.LogLevel);
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow = services.GamesWindow(Dispatcher);
            MainWindow.Show();
        }
        catch (Exception error)
        {
            ErrorReporter.Report(error, UnexpectedError);
            Shutdown(1);
        }
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ErrorReporter.Report(e.Exception, UnexpectedError);
        e.Handled = true;
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        ErrorReporter.ReportWithoutWaiting(e.Exception, UnexpectedError);
        e.SetObserved();
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e) =>
        ErrorReporter.Report(e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()), UnexpectedError);
}
