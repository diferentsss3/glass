using System.Windows;

namespace GlassStudio;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "Glass Studio");
            args.Handled = true;
        };

        if (e.Args.Contains("--restore"))
        {
            try { WindowsTheme.Restore(); } catch { /* удаление не должно зависать на ошибке */ }
            Shutdown();
            return;
        }
        if (e.Args.Contains("--dock"))
        {
            if (!DockWindow.TryStart()) Shutdown();
            return;
        }
        new MainWindow().Show();
    }
}
