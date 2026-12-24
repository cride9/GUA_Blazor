using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StoryStudio.Models;

namespace StoryStudio.Audio;

/// <summary>A recorded line. Word times are seconds from the start of the clip.</summary>
public sealed record VoiceClip(float[] Samples, IReadOnlyList<Word> Words)
{
    public double Seconds => (double)Samples.Length / Pcm.SampleRate;
}

/// <summary>Gets the voice lines from the local voice server (voice/server.py).</summary>
public sealed class VoiceClient(HttpClient http, Ffmpeg ffmpeg, IOptions<StudioOptions> options)
{
    private sealed record Line(string Text, string Voice, string Emotion, string Output);
    private sealed record Spoken(string Output, List<Word>? Words);
    private sealed record Reply(List<Spoken> Lines);

    /// <summary>One clip for every shot, null where nobody speaks.</summary>
    public async Task<IReadOnlyList<VoiceClip?>> RecordAsync(Episode episode, string folder, CancellationToken ct)
    {
        Directory.CreateDirectory(folder);
        var voices = episode.Cast.ToDictionary(c => c.Id, c => c.Voice);

        var lines = episode.Shots
            .Select((shot, i) => (shot, i))
            .Where(x => x.shot.Text.Trim() != "")
            .ToDictionary(x => x.i, x => new Line(x.shot.Text, voices[x.shot.Speaker], x.shot.Emotion, Path.GetFullPath(Path.Combine(folder, $"{x.i:00}.wav"))));

        // Sent as one string: the voice server needs a Content-Length, which PostAsJsonAsync leaves out.
        using var body = new StringContent(JsonSerializer.Serialize(new { lines = lines.Values }, Json.Options), Encoding.UTF8, "application/json");
        using var response = await http.PostAsync($"{options.Value.VoiceUrl.TrimEnd('/')}/speak", body, ct);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"The voice server failed: {await response.Content.ReadAsStringAsync(ct)}");
        var reply = await response.Content.ReadFromJsonAsync<Reply>(Json.Options, ct) ?? throw new JsonException("The voice server sent an empty reply.");
        var words = reply.Lines.ToDictionary(l => l.Output, l => l.Words);

        var clips = new VoiceClip?[episode.Shots.Count];
        foreach (var (i, line) in lines) clips[i] = await LoadAsync(line, words.GetValueOrDefault(line.Output), ct);
        return clips;
    }

    private async Task<VoiceClip> LoadAsync(Line line, List<Word>? words, CancellationToken ct)
    {
        var samples = Pcm.TrimAndLevel(await ffmpeg.DecodeAsync(line.Output, ct), out var cut);
        var seconds = (double)samples.Length / Pcm.SampleRate;
        var timed = words is { Count: > 0 }
            ? words.Select(w => new Word(w.Text.Trim(), Math.Clamp(w.Start - cut, 0, seconds), Math.Clamp(w.End - cut, 0, seconds))).ToList()
            : WordTiming.Estimate(line.Text, seconds);
        return new VoiceClip(samples, timed);
    }
}
