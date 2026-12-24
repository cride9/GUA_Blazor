namespace StoryStudio.Audio;

/// <summary>Mono sound as floats, all at one sample rate.</summary>
public static class Pcm
{
    public const int SampleRate = 48000;

    public static double Rms(IReadOnlyCollection<float> samples) =>
        samples.Count == 0 ? 0 : Math.Sqrt(samples.Sum(s => (double)s * s) / samples.Count);

    /// <summary>Cuts the silence off both ends and brings the line to the same loudness as the others.</summary>
    public static float[] TrimAndLevel(float[] samples, out double cutSeconds, double level = 0.12)
    {
        const float quiet = 0.012f;
        var first = Array.FindIndex(samples, s => Math.Abs(s) > quiet);
        if (first < 0) { cutSeconds = 0; return samples; }
        var from = Math.Max(0, first - SampleRate / 60);
        var to = Math.Min(samples.Length, Array.FindLastIndex(samples, s => Math.Abs(s) > quiet) + SampleRate / 20);
        cutSeconds = (double)from / SampleRate;
        var cut = samples[from..to];
        var gain = (float)(level / Math.Max(Rms(cut), 1e-4));
        for (var i = 0; i < cut.Length; i++) cut[i] *= gain;
        return cut;
    }

    public static void MixInto(float[] target, IReadOnlyList<float> source, double atSeconds, float gain)
    {
        var start = Math.Max(0, (int)(atSeconds * SampleRate));
        for (var i = 0; i < source.Count && start + i < target.Length; i++) target[start + i] += source[i] * gain;
    }

    public static void WriteWav(string path, float[] samples)
    {
        using var w = new BinaryWriter(File.Create(path));
        var bytes = samples.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(SampleRate); w.Write(SampleRate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(bytes);
        foreach (var s in samples) w.Write((short)(Math.Tanh(s) * short.MaxValue)); // tanh: loud moments saturate softly instead of clipping
    }
}
