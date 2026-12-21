using System.Windows;

namespace Artigo33.Launcher;

public partial class App : Application
{
    Mutex? single;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        bool ui = e.Args is ["--ui", _];
        single = new Mutex(false, ui ? @"Local\Artigo33.Launcher" : @"Local\Artigo33.Supervisor");
        try { if (!single.WaitOne(0)) { Shutdown(); return; } }
        catch (AbandonedMutexException) { }
        try
        {
            if (ui)
            {
                using var ready = EventWaitHandle.OpenExisting(e.Args[1]);
                var window = new MainWindow();
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                window.ContentRendered += Signal;
                window.Show();
                await window.Rendered.Task;
                return;

                void Signal(object? sender, EventArgs args)
                {
                    window.ContentRendered -= Signal;
                    ready.Set();
                    window.Rendered.TrySetResult();
                }
            }
            await Task.Run(Supervisor.Run);
            Shutdown();
        }
        catch (Exception ex)
        {
            if (!ui) MessageBox.Show(ex.Message, "Artigo33", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
