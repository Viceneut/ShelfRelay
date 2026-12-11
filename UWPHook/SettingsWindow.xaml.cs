using System.Windows;
using UWPHook.Presentation.Settings;

namespace UWPHook;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel settings)
    {
        InitializeComponent();
        DataContext = settings;
        settings.CloseRequested += (_, _) => Close();
        Closing += (_, e) => e.Cancel = !settings.ConfirmClose();
    }
}
