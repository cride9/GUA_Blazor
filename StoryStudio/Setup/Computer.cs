using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace StoryStudio.Setup;

/// <summary>What this computer has for the models, in GB. <see cref="Card"/> is 0 without an NVIDIA card.</summary>
public sealed record Computer(double Card, double Memory)
{
    public static Computer Inspect() => new(CardMemory(), GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1e9);

    private static double CardMemory()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("nvidia-smi", ["--query-gpu=memory.total", "--format=csv,noheader,nounits"]) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true })!;
            var cards = process.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            process.WaitForExit();
            return cards.Select(c => double.TryParse(c, CultureInfo.InvariantCulture, out var megabytes) ? megabytes / 1024 : 0).DefaultIfEmpty().Max();
        }
        catch (Win32Exception) { return 0; } // no NVIDIA driver
    }
}
