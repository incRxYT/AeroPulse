using System.Windows;
using System.Windows.Threading;

namespace AeroPulse;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += App_DispatcherUnhandledException;
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show($"AeroPulse hit an unexpected error but stayed open.\n\n{e.Exception.Message}", "AeroPulse");
        e.Handled = true;
    }
}
