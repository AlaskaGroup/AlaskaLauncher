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
    internal const string Cancelled = "Profile change cancelled.";

    // The official guidance is 1024 MiB for 8-10 GB cards and 2048 MiB for 12 GB+.
    // Use the safer smaller value when the adapter memory cannot be read.
    internal static int RecommendedHeapMiB(int? memoryMiB) => memoryMiB is >= 12288 ? 2048 : 1024;

    internal static string Already(int sizeMiB) => sizeMiB switch
    {
        1024 => "The NVIDIA shader heap is already set to 1024 MiB.",
        2048 => "The NVIDIA shader heap is already set to 2048 MiB.",
        _ => $"The NVIDIA shader heap is already set to {sizeMiB} MiB."
    };

    internal static string Done(int sizeMiB) => sizeMiB switch
    {
        1024 => "NVIDIA shader heap set to 1024 MiB. The change takes effect on the next game launch.",
        2048 => "NVIDIA shader heap set to 2048 MiB. The change takes effect on the next game launch.",
        _ => $"NVIDIA shader heap set to {sizeMiB} MiB. The change takes effect on the next game launch."
    };

    internal static ProcessStartInfo Command(string exe, bool apply, bool elevate, int sizeMiB)
    {
        var start = new ProcessStartInfo(exe) {
            WorkingDirectory = Path.GetDirectoryName(exe)!,
            UseShellExecute = elevate, CreateNoWindow = true,
            RedirectStandardOutput = !elevate, RedirectStandardError = !elevate,
            ArgumentList = { "nv-profile" }
        };
        if (apply) {
            start.ArgumentList.Add("--mb");
            start.ArgumentList.Add(sizeMiB.ToString());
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

    internal static async Task<string> Apply(string exe, int sizeMiB, Func<ProcessStartInfo,Task<Result>> run,
        Func<LarpCityShaderHeap,bool> confirm, Func<bool> allowAdmin, Func<string,string> translate)
    {
        void RequireSuccess(Result result)
        {
            if (result.Code != 0) throw new IOException($"{translate(Failed)} {result.Code}");
        }
        async Task<LarpCityShaderHeap> Read()
        {
            var result = await run(Command(exe, false, false, sizeMiB));
            RequireSuccess(result);
            var rows = result.Output.Split('\n').Select(line => LarpCityShaderHeap.Parse(line.Trim()))
                .OfType<LarpCityShaderHeap>().Distinct().ToArray();
            if (rows.Length != 1) throw new IOException(translate(Unknown));
            return rows[0];
        }

        var current = await Read();
        if (current.SizeMiB == sizeMiB) return Already(sizeMiB);
        if (!confirm(current)) return Cancelled;
        var result = await run(Command(exe, true, false, sizeMiB));
        if (result.RequiresAdmin)
        {
            if (!allowAdmin()) return Cancelled;
            result = await run(Command(exe, true, true, sizeMiB));
        }
        RequireSuccess(result);
        if ((await Read()).SizeMiB != sizeMiB) throw new IOException(translate(Unknown));
        return Done(sizeMiB);
    }
}
