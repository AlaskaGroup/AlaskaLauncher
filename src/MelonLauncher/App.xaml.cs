using System.Windows;
namespace MelonLauncher;
public partial class App : Application
{
    readonly Mutex instance = new(false, @"Local\MelonLauncher.Desktop");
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
    }
}
