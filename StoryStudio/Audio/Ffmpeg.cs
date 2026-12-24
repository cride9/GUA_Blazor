using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Options;

namespace StoryStudio.Audio;

/// <summary>Runs ffmpeg.</summary>
public sealed class Ffmpeg(IOptions<StudioOptions> options)
{
    private readonly SemaphoreSlim _encoderCheck = new(1, 1);
    private string[]? _encoder;

    /// <summary>Reads any sound file as mono floats at <see cref="Pcm.SampleRate"/>.</summary>
    public async Task<float[]> DecodeAsync(string path, CancellationToken ct)
    {
        using var process = Start("-v", "error", "-i", path, "-f", "f32le", "-ac", "1", "-ar", $"{Pcm.SampleRate}", "-");
        using var bytes = new MemoryStream();
        var errors = process.StandardError.ReadToEndAsync(ct);
        await process.StandardOutput.BaseStream.CopyToAsync(bytes, ct);
        await FinishAsync(process, errors, ct);
        return MemoryMarshal.Cast<byte, float>(bytes.GetBuffer().AsSpan(0, (int)bytes.Length)).ToArray();
    }

    /// <summary>Encodes JPEG frames and a sound track to an mp4. The file only gets its final name once it is complete.</summary>
    public async Task EncodeAsync(IAsyncEnumerable<byte[]> frames, int fps, string audio, string output, CancellationToken ct)
    {
        var temporary = Path.ChangeExtension(output, ".part.mp4");
        string[] arguments =
        [
            "-y", "-v", "error", "-f", "image2pipe", "-c:v", "mjpeg", "-framerate", $"{fps}", "-i", "-", "-i", audio,
            "-vf", "scale=in_range=pc:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p",
            "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709",
            .. await EncoderAsync(ct), "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", temporary,
        ];
        using var process = Start(arguments);
        using var kill = ct.Register(() => { try { process.Kill(); } catch (InvalidOperationException) { /* already gone */ } });
        var errors = process.StandardError.ReadToEndAsync(ct);
        try
        {
            await foreach (var frame in frames.WithCancellation(ct)) await process.StandardInput.BaseStream.WriteAsync(frame, ct);
            process.StandardInput.Close();
        }
        catch (IOException) { /* ffmpeg stopped reading: its own message, reported below, says why */ }
        await FinishAsync(process, errors, ct);
        File.Move(temporary, output, overwrite: true);
    }

    /// <summary>The graphics card's encoder where there is one, the processor otherwise.</summary>
    private async Task<string[]> EncoderAsync(CancellationToken ct)
    {
        await _encoderCheck.WaitAsync(ct);
        try
        {
            if (_encoder is not null) return _encoder;
            string[] nvenc = ["-c:v", "h264_nvenc", "-preset", "p6", "-cq", "20", "-b:v", "0"];
            using var test = Start(["-v", "error", "-f", "lavfi", "-i", "color=s=640x360:d=0.1", .. nvenc, "-f", "null", "-"]);
            await test.StandardError.ReadToEndAsync(ct);
            await test.WaitForExitAsync(ct);
            return _encoder = test.ExitCode == 0 ? nvenc : ["-c:v", "libx264", "-preset", "veryfast", "-crf", "19"];
        }
        finally { _encoderCheck.Release(); }
    }

    private Process Start(params string[] arguments)
    {
        var info = new ProcessStartInfo(options.Value.FfmpegPath, arguments)
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true,
        };
        try { return Process.Start(info)!; }
        catch (System.ComponentModel.Win32Exception e) { throw new InvalidOperationException($"ffmpeg was not found ({options.Value.FfmpegPath}). Install it, or set StoryStudio:FfmpegPath.", e); }
    }

    private static async Task FinishAsync(Process process, Task<string> errors, CancellationToken ct)
    {
        await process.WaitForExitAsync(ct);
        if (process.ExitCode != 0) throw new InvalidOperationException($"ffmpeg failed: {(await errors).Trim()}");
    }
}
