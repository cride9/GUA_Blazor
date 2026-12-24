using System.Text.Json;
using StoryStudio.Models;

namespace StoryStudio.Saga;

/// <summary>Remembers the series across episodes and restarts. Rejected videos do not count.</summary>
public sealed class SeriesMemory(StoryStore store)
{
    /// <summary>Episode 1, which comes with the app.</summary>
    private static readonly Lazy<(Chapter Chapter, Episode Episode)> Pilot = new(() => (ReadExample<Chapter>("long-necks.chapter.json"), ReadExample<Episode>("long-necks.json")));

    public SeriesSoFar Load(StoryRecord? except = null)
    {
        var told = Told().Where(t => t.Record != except).ToList();
        var episodes = told.Select(t => store.Episode(t.Record)).OfType<Episode>().Reverse().Append(Pilot.Value.Episode); // newest first
        return new SeriesSoFar(
            [Pilot.Value.Chapter, .. told.Select(t => t.Chapter)],
            [.. episodes.SelectMany(e => e.Cast).Where(c => c.Id != Vocabulary.Hero).GroupBy(c => c.Id).Select(g => g.Last())]); // the first look someone had stays
    }

    /// <summary>The newest episode whose memory can be corrected by hand.</summary>
    public (StoryRecord Record, Chapter Chapter)? Latest => Told().Select(t => ((StoryRecord, Chapter)?)t).LastOrDefault();

    private IEnumerable<(StoryRecord Record, Chapter Chapter)> Told() =>
        from record in store.All
        where record.Continues && record.State != StoryState.Rejected
        let chapter = store.Chapter(record)
        where chapter is not null
        orderby chapter.Number, record.Created
        select (record, chapter);

    private static T ReadExample<T>(string name) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Examples", name)), Json.Options)!;
}
