using StoryStudio.Models;

namespace StoryStudio.Audio;

/// <summary>Puts voices, sound effects and music on one track.</summary>
public sealed class SoundMixer(Ffmpeg ffmpeg, StudioAssets assets)
{
    private const float MusicGain = 0.30f, MusicUnderVoice = 0.17f;

    private static readonly Dictionary<string, float> EffectGain = new()
    {
        ["crack"] = 0.65f, ["pop"] = 0.5f, ["whoosh"] = 0.35f, ["boing"] = 0.4f, ["shrink"] = 0.35f, ["crash"] = 0.7f,
        ["boom"] = 0.6f, ["shake"] = 0.5f, ["sparkle"] = 0.3f, ["wind"] = 0.35f,
    };

    public async Task MixAsync(Episode episode, Timeline timeline, IReadOnlyList<VoiceClip?> clips, string output, CancellationToken ct)
    {
        var track = new float[(int)(timeline.Duration * Pcm.SampleRate)];
        AddMusic(track, await ffmpeg.DecodeAsync(assets.File($"sound/music-{episode.Music}.m4a"), ct), episode, timeline);

        var effects = new Dictionary<string, float[]>();
        foreach (var (shot, i) in episode.Shots.Select((s, i) => (s, i)))
        {
            var timing = timeline.Shots[i];
            if (clips[i] is { } clip) Pcm.MixInto(track, clip.Samples, timing.VoiceStart, 1);
            if (!EffectGain.TryGetValue(shot.Fx, out var gain)) continue;
            if (!effects.TryGetValue(shot.Fx, out var sound)) effects[shot.Fx] = sound = await ffmpeg.DecodeAsync(assets.File($"sound/{shot.Fx}.m4a"), ct);
            Pcm.MixInto(track, sound, timing.Start + (shot.HitAt ?? 0.1), gain);
        }
        Pcm.WriteWav(output, track);
    }

    /// <summary>Loops the music, turns it down under voices, and stops it where a shot asks for silence.</summary>
    private static void AddMusic(float[] track, float[] music, Episode episode, Timeline timeline)
    {
        var cut = episode.Shots.FindIndex(s => s.CutMusic);
        var end = cut < 0 ? track.Length : Math.Min(track.Length, (int)(timeline.Shots[cut].Start * Pcm.SampleRate));
        const int fade = Pcm.SampleRate / 3;
        var level = MusicGain; var shot = 0;
        for (var i = 0; i < end; i++)
        {
            var t = (double)i / Pcm.SampleRate;
            while (shot < timeline.Shots.Count - 1 && t >= timeline.Shots[shot].End) shot++;
            var speaking = t > timeline.Shots[shot].VoiceStart - 0.1 && t < timeline.Shots[shot].VoiceEnd + 0.1;
            level += ((speaking ? MusicUnderVoice : MusicGain) - level) / (Pcm.SampleRate * 0.12f);
            track[i] += music[i % music.Length] * level * Math.Min(1f, (end - i) / (float)fade);
        }
    }
}
