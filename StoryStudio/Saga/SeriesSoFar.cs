using StoryStudio.Models;

namespace StoryStudio.Saga;

/// <summary>The story up to now, as the writer gets it.</summary>
public sealed record SeriesSoFar(IReadOnlyList<Chapter> Chapters, IReadOnlyList<CastMember> People)
{
    // Older episodes live on in the facts, so what the model reads does not grow with the series.
    private const int RecentChapters = 12, MostPeople = 14;

    public static readonly SeriesSoFar Nothing = new([], []);

    public bool IsEmpty => Chapters.Count == 0;
    public int NextNumber => IsEmpty ? 1 : Chapters[^1].Number + 1;

    public string Recap => IsEmpty ? "" : $"""
        THE STORY SO FAR
        {Lines(Chapters.TakeLast(RecentChapters).Select(c => $"Episode {c.Number}, {c.Title}: {c.Summary}"))}

        TRUE BY NOW
        {Lines(Chapters[^1].Facts)}

        OPEN QUESTIONS
        {Lines(Chapters[^1].OpenQuestions)}

        KNOWN PEOPLE (id, name, voice)
        {Lines(People.Take(MostPeople).Select(p => $"{p.Id}, {p.Name}, {p.Voice}"))}
        """;

    /// <summary>For the camera step: who starts the episode with a changed body.</summary>
    public string Bodies => IsEmpty ? "" : string.Join("; ", Chapters[^1].Bodies);

    /// <summary>Someone the viewers know always looks and sounds the same.</summary>
    public CastMember Recognize(CastMember member) => People.FirstOrDefault(p => p.Id == member.Id) ?? member;

    private static string Lines(IEnumerable<string> items) => string.Join("\n", items.Select(i => $"- {i}").DefaultIfEmpty("- nothing"));
}
