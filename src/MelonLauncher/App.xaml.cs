using System.Windows;
namespace MelonLauncher;
public partial class App : Application
{
    readonly Mutex instance=new(false,@"Local\MelonLauncher.Desktop");
    protected override void OnStartup(StartupEventArgs e)
    {
        try { if(!instance.WaitOne(0)){ Shutdown(); return; } }
        catch(AbandonedMutexException){}
        base.OnStartup(e);
    }
}
