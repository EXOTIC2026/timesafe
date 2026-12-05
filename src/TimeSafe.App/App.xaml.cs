using System.Windows;

namespace TimeSafe.App;

public partial class App : Application
{
    private Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        bool auto = e.Args.Contains("--auto");
        _mutex = new Mutex(true, @"Global\TimeSafeV2", out bool first);
        if (!first)
        {
            if (!auto) MessageBox.Show("TimeSafe est déjà ouvert, ou une sauvegarde automatique est en cours.", "TimeSafe");
            Shutdown();
            return;
        }
        if (auto)
        {
            Task.Run(() =>
            {
                try { Services.CreateCoordinator().RunNow(Services.Config.Load()); }
                catch { }
                finally { Dispatcher.Invoke(Shutdown); }
            });
            return;
        }
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        new MainWindow().Show();
    }
}
