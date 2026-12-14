using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("AlaskaLauncher Setup")]
[assembly: AssemblyProduct("AlaskaLauncher")]

internal static class Setup
{
    // Quote each argument according to Windows command-line escaping rules.
    static string Quote(string value)
    {
        var result = new System.Text.StringBuilder("\"");
        int slashes = 0;
        foreach (char c in value)
        {
            if (c == '\\') { slashes++; continue; }
            if (c == '"') result.Append('\\', slashes + 1);
            result.Append('\\', slashes).Append(c);
            slashes = 0;
        }
        return result.Append('\\', slashes * 2).Append('"').ToString();
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0].StartsWith("/portable=", StringComparison.OrdinalIgnoreCase))
            return PortableWizard.Unpack(args[0].Substring(10));
        if (Array.Exists(args, a => a.Equals("/portable", StringComparison.OrdinalIgnoreCase)))
            return PortableWizard.ShowSetup();
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(local)) return PortableWizard.ShowSetup();
        string work = Path.Combine(local,
            "AlaskaLauncher", "SetupTemp");
        string folder = null, wizard = null;

        try
        {
            string id = Guid.NewGuid().ToString("N");
            try { folder = Directory.CreateDirectory(Path.Combine(work,id)).FullName; }
            catch (UnauthorizedAccessException) { return PortableWizard.ShowSetup(); }
            wizard = Path.Combine(folder, "AlaskaLauncher-Wizard.exe");
            using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("Wizard"))
            using (var output = new FileStream(wizard, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                input.CopyTo(output);
            var start = new ProcessStartInfo(wizard, string.Join(" ", Array.ConvertAll(args, Quote)));
            start.UseShellExecute = false;
            start.EnvironmentVariables["TEMP"] = work;
            start.EnvironmentVariables["TMP"] = work;
            using (var process = Process.Start(start))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message + Environment.NewLine + work, "AlaskaLauncher Setup",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        finally
        {
            try
            {
                if (wizard != null) File.Delete(wizard);
                if (folder != null) Directory.Delete(folder);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
