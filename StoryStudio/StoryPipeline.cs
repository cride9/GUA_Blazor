using Microsoft.Extensions.Options;
using StoryStudio.Audio;
using StoryStudio.Models;
using StoryStudio.Rendering;
using StoryStudio.Saga;
using StoryStudio.Setup;
using StoryStudio.Writing;

namespace StoryStudio;

/// <summary>Makes one video: write, record, mix, render. A story that failed carries on from the script it already has.</summary>
public sealed class StoryPipeline(StoryStore store, StoryWriter writer, SeriesMemory memory, Chronicler chronicler, VoiceClient voices, StudioSetup setup, SoundMixer mixer, VideoRenderer renderer, IOptions<StudioOptions> options)
{
    public async Task MakeAsync(StoryRecord record, IProgress<double> progress, CancellationToken ct)
    {
        var folder = store.Folder(record);
        var episode = await WriteAsync(record, ct);

        Enter(record, StoryState.Recording);
        await setup.FreeCardAsync(ct);
        var clips = await voices.RecordAsync(episode, Path.Combine(folder, "voice"), ct);
        var timeline = TimelineBuilder.Build(episode, clips, options.Value.MinSeconds);
        var sound = Path.Combine(folder, "sound.wav");
        await mixer.MixAsync(episode, timeline, clips, sound, ct);
        record.Seconds = Math.Round(timeline.Duration, 1);

        Enter(record, StoryState.Rendering);
        await renderer.RenderAsync(episode, timeline, sound, store.Video(record), progress, ct);
        Enter(record, StoryState.Ready);
    }

    /// <summary>Writes the episode, and for the series also what later episodes need to know. Steps already done are kept.</summary>
    private async Task<Episode> WriteAsync(StoryRecord record, CancellationToken ct)
    {
        var (episode, chapter) = (store.Episode(record), store.Chapter(record));
        if (episode is not null && (chapter is not null || !record.Continues)) return episode;

        Enter(record, StoryState.Writing);
        var series = record.Continues ? memory.Load(except: record) : SeriesSoFar.Nothing;
        if (episode is null)
        {
            // The series knows its past from its memory, and may well come back to an old rule.
            var earlier = record.Continues ? [] : store.All.Where(r => r.Title != "").Take(40).Select(r => $"{r.Title}: {r.Caption}");
            store.SaveEpisode(record, episode = await writer.WriteAsync(record.Wish, series, earlier, ct));
            (record.Title, record.Caption) = (episode.Title, episode.FullCaption);
        }
        if (record.Continues)
        {
            chapter = await chronicler.WriteAsync(episode, series, ct);
            store.SaveChapter(record, chapter);
            record.Number = chapter.Number;
            record.Caption = $"Part {chapter.Number}. {episode.FullCaption}";
        }
        return episode;
    }

    private void Enter(StoryRecord record, StoryState state)
    {
        (record.State, record.Error) = (state, null);
        store.Save(record);
    }
}
