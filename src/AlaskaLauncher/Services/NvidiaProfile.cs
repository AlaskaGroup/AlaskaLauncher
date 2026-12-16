using System.Diagnostics;
using System.IO;
using AlaskaLauncher.Models;

namespace AlaskaLauncher.Services;

internal static class NvidiaProfile
{
    internal record Result(int Code, string Output)
    {
        internal bool RequiresAdmin => Code == 740 || (Code != 0 &&
            Output.Contains("run this from an administrator prompt", StringComparison.OrdinalIgnoreCase));
    }

    internal const string Failed = "NVIDIA profile command failed. Exit code";
    internal const string Unknown = "Cannot verify the NVIDIA profile. Check the NVIDIA driver and LarpCity version.";
    internal const string Already = "The NVIDIA shader heap is already set to 2048 MiB.";
    internal const string Done = "NVIDIA shader heap set to 2048 MiB. The change takes effect on the next game launch.";
    internal const string Cancelled = "Profile change cancelled.";

    internal static ProcessStartInfo Command(string exe, bool apply, bool elevate)
    {
        var start = new ProcessStartInfo(exe) {
            WorkingDirectory = Path.GetDirectoryName(exe)!,
            UseShellExecute = elevate, CreateNoWindow = true,
            RedirectStandardOutput = !elevate, RedirectStandardError = !elevate,
            ArgumentList = { "nv-profile" }
        };
        if (apply) {
            start.ArgumentList.Add("--mb");
            start.ArgumentList.Add("2048");
        }
        if (elevate) start.Verb = "runas";
        return start;
    }

    internal static async Task<Result> Run(ProcessStartInfo start)
    {
        using var process = Process.Start(start) ?? throw new IOException(start.FileName);
        var stdout = start.RedirectStandardOutput ? process.StandardOutput.ReadToEndAsync() : Task.FromResult("");
        var stderr = start.RedirectStandardError ? process.StandardError.ReadToEndAsync() : Task.FromResult("");
        await process.WaitForExitAsync();
        return new(process.ExitCode, await stdout + "\n" + await stderr);
    }

    internal static async Task<string> Apply(string exe, Func<ProcessStartInfo,Task<Result>> run,
        Func<LarpCityShaderHeap,bool> confirm, Func<bool> allowAdmin, Func<string,string> translate)
    {
        void RequireSuccess(Result result)
        {
            if (result.Code != 0) throw new IOException($"{translate(Failed)} {result.Code}");
        }
        async Task<LarpCityShaderHeap> Read()
        {
            var result = await run(Command(exe, false, false));
            RequireSuccess(result);
            var rows = result.Output.Split('\n').Select(line => LarpCityShaderHeap.Parse(line.Trim()))
                .OfType<LarpCityShaderHeap>().Distinct().ToArray();
            if (rows.Length != 1) throw new IOException(translate(Unknown));
            return rows[0];
        }

        var current = await Read();
        if (current.SizeMiB == 2048) return Already;
        if (!confirm(current)) return Cancelled;
        var result = await run(Command(exe, true, false));
        if (result.RequiresAdmin)
        {
            if (!allowAdmin()) return Cancelled;
            result = await run(Command(exe, true, true));
        }
        RequireSuccess(result);
        if ((await Read()).SizeMiB != 2048) throw new IOException(translate(Unknown));
        return Done;
    }
}
