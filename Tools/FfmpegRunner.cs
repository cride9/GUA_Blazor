using System.Diagnostics;

namespace GUA_Blazor.Tools;

/// <summary>Runs ffmpeg for the media tools. Arguments are passed one by one, so file names need no quoting.</summary>
internal static class FfmpegRunner
{
    internal static async Task RunAsync(TimeSpan limit, params string[] arguments)
    {
        var info = new ProcessStartInfo("ffmpeg", ["-y", "-nostdin", "-v", "error", .. arguments]) { RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        using var process = Process.Start(info) ?? throw new InvalidOperationException("ffmpeg did not start.");
        using var timeout = new CancellationTokenSource(limit);
        var errors = process.StandardError.ReadToEndAsync();
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"ffmpeg was stopped after {limit.TotalMinutes:0} minutes.");
        }
        if (process.ExitCode != 0) throw new InvalidOperationException($"ffmpeg failed: {(await errors).Trim()}");
    }
}
