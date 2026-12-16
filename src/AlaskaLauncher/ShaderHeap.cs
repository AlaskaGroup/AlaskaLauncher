using System.ComponentModel;

namespace AlaskaLauncher;

public partial class MainWindow
{
    async void FixShaderHeap(string key)
    {
        try { Edit(); }
        catch (Exception ex) { Error(ex); return; }
        busy = true;
        string message = NvidiaProfile.Cancelled;
        try
        {
            var folder = ManagedRunners.Folder(Root, key);
            // Never substitute another copy for a damaged managed installation.
            if (!Directory.Exists(folder) && (p.Folder != "" || p.RunnerKey == "") &&
                string.Equals(LarpCityBuild.InstalledPlatform(Runner), "Windows-" + key, StringComparison.OrdinalIgnoreCase))
                folder = Runner;
            var exe = Path.GetFullPath(Path.Combine(folder, "bin", "larp.exe"));
            Notice(T("Checking NVIDIA profile…"));
            Task<NvidiaProfile.Result> Run(ProcessStartInfo start)
            {
                RunnerPackage.RequireRealFolder(start.WorkingDirectory);
                if (!File.Exists(exe)) throw new FileNotFoundException(T("larp.exe was not found. Install or locate the selected LarpCity version.") + "\n" + exe);
                if ((File.GetAttributes(exe) & FileAttributes.ReparsePoint) != 0) throw new IOException(exe);
                return NvidiaProfile.Run(start);
            }
            message = await NvidiaProfile.Apply(exe, Run,
                profile => Ask(exe + "\n\n" + T("NVIDIA uses a shared profile for larp.exe. This can affect other installations and all applications using these profiles. Set the shader heap to 2048 MiB?") +
                    "\n\n" + string.Join(", ", new[] { profile.Profile, "Larp (shader heap)" }.OfType<string>().Distinct())),
                () => Ask(T("The NVIDIA driver requires administrator rights. Retry the profile change as administrator?") + "\n\n" + exe), T);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { message = NvidiaProfile.Cancelled; }
        catch (Exception ex) { busy = false; Error(ex); return; }
        finally
        {
            busy = false;
            if (page == "Launch") Go(page);
        }
        Notice(T(message));
        if (message != NvidiaProfile.Cancelled)
            MessageBox.Show(this, T(message), "NVIDIA Shader Heap Fix", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
