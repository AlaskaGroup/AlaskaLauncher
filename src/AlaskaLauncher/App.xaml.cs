using System.Windows;
namespace AlaskaLauncher;
public partial class App : Application
{
#if VISUAL_CHECK
    readonly Mutex instance = new(false, @"Local\AlaskaLauncher.VisualCheck");
#else
    readonly Mutex instance = new(false, @"Local\AlaskaLauncher.Desktop");
#endif
    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args is ["--after", var pid] && int.TryParse(pid, out var id))
        {
            try { using var old = System.Diagnostics.Process.GetProcessById(id); old.WaitForExit(15000); }
            catch (ArgumentException) { }
        }
        try { if (!instance.WaitOne(0)) { Shutdown(); return; } }
        catch (AbandonedMutexException) { }
        base.OnStartup(e);
        if (Services.Preferences.Load(AlaskaLauncher.MainWindow.Config).SkipSplash)
        {
            MainWindow = new MainWindow();
            MainWindow.Show();
            return;
        }
        var splash = new LoadingWindow(true);
        splash.ContentRendered += ShowLauncher;
        splash.Show();

        async void ShowLauncher(object? sender, EventArgs args)
        {
            splash.ContentRendered -= ShowLauncher;
            var minimum = Task.Delay(1550);
            var launcher = new MainWindow();
            await minimum;
            if (!splash.IsVisible) return;
            MainWindow = launcher;
            launcher.Closed += (_, _) => { if (splash.IsVisible) splash.Close(); };
            launcher.ContentRendered += HideLogo;
            launcher.Show();
            void HideLogo(object? source, EventArgs rendered)
            {
                launcher.ContentRendered -= HideLogo;
                splash.Close();
            }
        }
    }
}
