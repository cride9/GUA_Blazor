using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StoryStudio.Audio;
using StoryStudio.Models;

namespace StoryStudio.Rendering;

/// <summary>Draws every frame in a headless browser (wwwroot/studio) and hands them to ffmpeg.</summary>
public sealed class VideoRenderer(Ffmpeg ffmpeg, StudioAssets assets, IOptions<StudioOptions> options)
{
    private static readonly TimeSpan PageStart = TimeSpan.FromSeconds(20);

    public async Task RenderAsync(Episode episode, Timeline timeline, string audio, string output, IProgress<double> progress, CancellationToken ct)
    {
        var settings = options.Value;
        await using var browser = await HeadlessBrowser.OpenAsync(assets.File("render.html"), BrowserLocator.Find(settings.BrowserPath), settings.BrowserArgs, ct);
        await WaitForPageAsync(browser, ct);

        var job = JsonSerializer.Serialize(new { episode, timeline }, Json.Options);
        var info = await browser.EvaluateAsync($"studio.load({job})", ct);
        var (frames, fps) = ((int)info!["frames"]!, (int)info["fps"]!);
        await ffmpeg.EncodeAsync(FramesAsync(browser, frames, progress, ct), fps, audio, output, ct);
    }

    private static async Task WaitForPageAsync(HeadlessBrowser browser, CancellationToken ct)
    {
        for (var until = DateTime.UtcNow + PageStart; DateTime.UtcNow < until; await Task.Delay(100, ct))
            if ((bool?)await browser.EvaluateAsync("typeof studio === 'object'", ct) == true) return;
        throw new TimeoutException("The renderer page did not load.");
    }

    private static async IAsyncEnumerable<byte[]> FramesAsync(HeadlessBrowser browser, int count, IProgress<double> progress, [EnumeratorCancellation] CancellationToken ct)
    {
        for (var n = 0; n < count; n++)
        {
            yield return Convert.FromBase64String((string)(await browser.EvaluateAsync($"studio.jpeg({n})", ct))!);
            progress.Report((n + 1.0) / count);
        }
    }
}
