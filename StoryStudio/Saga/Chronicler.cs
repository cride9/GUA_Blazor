using StoryStudio.Models;
using StoryStudio.Writing;

namespace StoryStudio.Saga;

/// <summary>Writes down what an episode changed, for the episodes after it.</summary>
public sealed class Chronicler(LlmClient llm)
{
    private sealed record Notes(string Summary, List<string> Facts, List<string> OpenQuestions);

    public async Task<Chapter> WriteAsync(Episode episode, SeriesSoFar before, CancellationToken ct)
    {
        var names = episode.Cast.ToDictionary(c => c.Id, c => c.Name);
        var lines = string.Join("\n", episode.Shots.Where(s => s.Text != "").Select(s => $"{names.GetValueOrDefault(s.Speaker, s.Speaker)}: {s.Text}"));
        var notes = await llm.AskAsync<Notes>(Prompts.Chapter, $"{before.Recap}\n\nTHE NEW EPISODE: {episode.Title}\n{lines}\n\nBODIES AT THE END: {string.Join("; ", Bodies(episode))}", Schema.Chapter, 0.3, ct);
        return new Chapter { Number = before.NextNumber, Title = episode.Title, Summary = notes.Summary, Facts = notes.Facts, OpenQuestions = notes.OpenQuestions, Bodies = Bodies(episode) };
    }

    /// <summary>Read off the shots instead of asked for, so it is always right.</summary>
    internal static List<string> Bodies(Episode episode)
    {
        var bodies = new List<string>();
        foreach (var id in episode.Cast.Select(c => c.Id))
        {
            var shots = episode.Shots.SelectMany(s => s.Actors).Where(a => a.Id == id).ToList();
            (string Name, double Normal, double? Last)[] parts =
            [
                ("neck", 0, shots.LastOrDefault(a => a.Neck is not null)?.Neck), ("stretch", 0, shots.LastOrDefault(a => a.Stretch is not null)?.Stretch),
                ("head", 1, shots.LastOrDefault(a => a.Head is not null)?.Head), ("scale", 1, shots.LastOrDefault(a => a.Scale is not null)?.Scale),
                ("opacity", 1, shots.LastOrDefault(a => a.Opacity is not null)?.Opacity),
            ];
            var changed = parts.Where(p => p.Last is { } last && Math.Abs(last - p.Normal) > 0.15).Select(p => FormattableString.Invariant($"{p.Name} {p.Last}")).ToList();
            if (changed.Count > 0) bodies.Add($"{id}: {string.Join(", ", changed)}");
        }
        return bodies;
    }
}
