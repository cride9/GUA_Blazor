using StoryStudio.Models;

namespace StoryStudio.Audio;

/// <summary>Guesses when each word is said, for when the voice server has no aligner installed.</summary>
public static class WordTiming
{
    public static List<Word> Estimate(string text, double seconds)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var weights = words.Select((w, i) => Weight(w, last: i == words.Length - 1)).ToArray();
        var perUnit = seconds / Math.Max(weights.Sum(), 1);
        var result = new List<Word>();
        double t = 0;
        foreach (var (word, weight) in words.Zip(weights)) { result.Add(new Word(word, t, t + weight * perUnit)); t += weight * perUnit; }
        return result;
    }

    /// <summary>Longer words take longer, and punctuation brings a pause.</summary>
    private static double Weight(string word, bool last)
    {
        var pause = last ? 0 : word[^1] switch { '.' or '?' or '!' => 4.5, ',' or ';' or ':' => 2.5, _ => 0 };
        return word.Count(char.IsLetterOrDigit) + 1.6 + pause;
    }
}
