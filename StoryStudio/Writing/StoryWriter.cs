using System.Text.Json;
using Microsoft.Extensions.Options;
using StoryStudio.Models;
using StoryStudio.Saga;

namespace StoryStudio.Writing;

/// <summary>Writes an episode in four steps: premises, script, edit, camera. Small steps suit a local model better than one big one.</summary>
public sealed class StoryWriter(LlmClient llm, IOptions<StudioOptions> options)
{
    private const int MinWords = 165;

    private sealed record Idea(string Rule, string Catchphrase, string WhyItHooks, string Ending, double Score);
    private sealed record IdeaList(List<Idea> Ideas);
    private sealed record Line(string Speaker, string Text, string Emotion);
    private sealed record Script(string Title, string Caption, List<string> Hashtags, string Music, List<CastMember> Cast, List<Line> Lines)
    {
        public int Words => Lines.Sum(l => l.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length);
    }
    private sealed record ShotList(List<Shot> Shots);

    /// <param name="wish">What the person wants the story to be about. Empty: the model picks.</param>
    /// <param name="series">What happened before. Empty for a story that stands alone.</param>
    /// <param name="earlier">Titles and captions already used, so that stories do not repeat.</param>
    public async Task<Episode> WriteAsync(string wish, SeriesSoFar series, IEnumerable<string> earlier, CancellationToken ct)
    {
        var idea = await FindIdeaAsync(wish, series, earlier, ct);
        var script = await llm.AskAsync<Script>(Prompts.Script + Next(series), $"{series.Recap}\n\nThe premise:\n{Show(idea)}\n\n{(wish == "" ? "" : $"The person asked for: {wish}")}", Schema.Script, 0.9, ct);
        var edited = await llm.AskAsync<Script>(Prompts.Edit + Next(series), $"{series.Recap}\n\n{Show(script)}", Schema.Script, 0.7, ct);
        if (edited.Words >= MinWords || edited.Words >= script.Words) script = edited; // an edit that only shortens would miss the minute
        if (script.Words < MinWords)
            script = await llm.AskAsync<Script>(Prompts.Edit, $"This script has {script.Words} words, too few. Add another escalation in the middle so that it has about 200.\n{Show(script)}", Schema.Script, 0.8, ct);
        return await DirectAsync(script, series, idea.Catchphrase, ct);
    }

    private async Task<Idea> FindIdeaAsync(string wish, SeriesSoFar series, IEnumerable<string> earlier, CancellationToken ct)
    {
        var used = string.Join("\n", earlier.Select(e => $"- {e}"));
        var request = (wish == "" ? "Surprise me." : $"The person wants: {wish}") + (used == "" ? "" : $"\n\nAlready made, do not repeat these rules or endings:\n{used}");
        var list = await llm.AskAsync<IdeaList>(Prompts.Ideas + (series.IsEmpty ? "" : Prompts.NextIdeas), $"{series.Recap}\n\n{request}", Schema.Ideas, 1.0, ct);
        return list.Ideas.MaxBy(i => i.Score) ?? throw new InvalidOperationException("The language model had no ideas.");
    }

    private async Task<Episode> DirectAsync(Script script, SeriesSoFar series, string catchphrase, CancellationToken ct)
    {
        List<CastMember> cast = [options.Value.Hero, .. script.Cast.Where(c => c.Id != Vocabulary.Hero).Select(series.Recognize)];
        var ids = cast.Select(c => c.Id).ToHashSet();
        var lines = string.Join("\n", script.Lines.Select((l, i) => $"{i + 1}. {(ids.Contains(l.Speaker) ? l.Speaker : Vocabulary.Hero)}: {l.Text}"));
        var people = string.Join(", ", cast.Select(c => $"{c.Id} ({c.Name})"));
        var list = await llm.AskAsync<ShotList>(Prompts.Shots, $"Cast: {people}\nCatchphrase: {catchphrase}\n{(series.Bodies == "" ? "" : $"Bodies at the end of the last episode, set them again where the person first appears if the story says they are still like that: {series.Bodies}\n")}\n{lines}", Schema.Shots(script.Lines.Count, ids), 0.7, ct);

        // The words come from the script, never from the camera step.
        foreach (var (shot, line) in list.Shots.Zip(script.Lines)) (shot.Speaker, shot.Text, shot.Emotion) = (line.Speaker, line.Text, line.Emotion);
        var episode = new Episode { Title = script.Title, Caption = script.Caption, Hashtags = script.Hashtags, Music = script.Music, Cast = cast, Shots = [.. list.Shots.Take(script.Lines.Count)] };
        Vocabulary.Repair(episode);
        return episode;
    }

    private static string Next(SeriesSoFar series) => series.IsEmpty ? "" : Prompts.NextScript;

    private static string Show(object value) => JsonSerializer.Serialize(value, value.GetType(), Json.Options);
}
