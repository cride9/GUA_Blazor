using StoryStudio.Models;

namespace StoryStudio.Audio;

/// <summary>Lines the shots up behind each other, each as long as its voice line and a short pause.</summary>
public static class TimelineBuilder
{
    private const double Lead = 0.06, Pause = 0.2, MaxExtraPause = 0.35, MinShot = 0.9, MinSlowShot = 2.2;
    private const int MouthFps = 30;

    public static Timeline Build(Episode episode, IReadOnlyList<VoiceClip?> clips, double minSeconds)
    {
        var lengths = episode.Shots.Zip(clips, Length).ToArray();

        // Slightly longer pauses rescue a story that only just misses the minimum. A much shorter one is left as it is.
        var missing = minSeconds - lengths.Sum();
        if (missing > 0) { var extra = Math.Min(MaxExtraPause, missing / lengths.Length + 0.005); for (var i = 0; i < lengths.Length; i++) lengths[i] += extra; }

        var shots = new List<ShotTiming>();
        double t = 0;
        foreach (var (clip, length) in clips.Zip(lengths))
        {
            var voice = t + Lead;
            shots.Add(clip is null
                ? new ShotTiming(t, t + length, t, t, [], [])
                : new ShotTiming(t, t + length, voice, voice + clip.Seconds,
                    [.. clip.Words.Select(w => new Word(w.Text, voice + w.Start, voice + w.End))], Mouth(clip)));
            t += length;
        }
        return new Timeline(t, shots);
    }

    private static double Length(Shot shot, VoiceClip? clip)
    {
        var length = clip is null ? shot.Seconds ?? 1.5 : Lead + clip.Seconds + Pause;
        return Math.Max(length, shot.Slow ? MinSlowShot : MinShot);
    }

    /// <summary>How far the mouth is open in each frame: the loudness of the voice, 0 to 1.</summary>
    private static double[] Mouth(VoiceClip clip)
    {
        var step = Pcm.SampleRate / MouthFps;
        var loudness = clip.Samples.Chunk(step).Select(Pcm.Rms).ToArray();
        var peak = Math.Max(loudness.DefaultIfEmpty().Max(), 1e-6);
        return [.. loudness.Select(l => Math.Round(Math.Min(1, l / peak * 1.15), 2))];
    }
}
