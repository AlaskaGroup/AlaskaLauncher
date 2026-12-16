using System.ComponentModel;
using System.Text;

namespace AlaskaLauncher;

public partial class MainWindow
{
    // LarpCity's F10 first-run offer changes resolution, upscaler and frame generation
    // while the title is already running. Its CLI applies the same proposal before a
    // launch. Running it once before the first start avoids that mid-session switch.
    // The recommended values, including the resolution, stay in place afterwards.
    void ApplyFirstRunRecommendations()
    {
        var info = new ProcessStartInfo(Exe)
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Runner,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        try { Configure(info, "series-x"); }
        catch (Exception ex)
        {
            Log("Warning: LarpCity's recommended settings could not be prepared: " + ex.Message, ConsoleLevel.Warn);
            return;
        }
        info.Arguments = "recommend --apply";
        Log("Preparing LarpCity's recommended settings for the first launch", ConsoleLevel.Start);
        try
        {
            using var process = Process.Start(info) ?? throw new IOException(Exe);
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(60000))
            {
                try { process.Kill(); } catch { }
                Log("Warning: LarpCity's recommendation timed out; continuing with the current settings.", ConsoleLevel.Warn);
                return;
            }
            var output = stdout.GetAwaiter().GetResult() + "\n" + stderr.GetAwaiter().GetResult();
            foreach (var raw in output.Split('\n'))
            {
                var line = StripConsoleCodes(raw).TrimEnd();
                if (line.Length > 0) Log(line, ClassifyOutput(line));
            }
            Log(process.ExitCode == 0
                    ? "LarpCity's recommended settings are ready for the first launch."
                    : "Warning: LarpCity could not apply its recommended settings (exit code " + process.ExitCode + ").",
                process.ExitCode == 0 ? ConsoleLevel.Info : ConsoleLevel.Warn);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            Log("Warning: LarpCity's recommended settings could not be prepared: " + ex.Message, ConsoleLevel.Warn);
        }
    }
}
