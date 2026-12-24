using Microsoft.Extensions.Options;
using StoryStudio.Audio;
using StoryStudio.Models;
using StoryStudio.Rendering;
using StoryStudio.Writing;

namespace StoryStudio;

/// <summary>Makes one video: write, record, mix, render. A story that failed carries on from the script it already has.</summary>
public sealed class StoryPipeline(StoryStore store, StoryWriter writer, VoiceClient voices, SoundMixer mixer, VideoRenderer renderer, IOptions<StudioOptions> options)
{
    public async Task MakeAsync(StoryRecord record, IProgress<double> progress, CancellationToken ct)
    {
        var folder = store.Folder(record);
        var episode = store.Episode(record);
        if (episode is null)
        {
            Enter(record, StoryState.Writing);
            episode = await writer.WriteAsync(record.Wish, store.All.Where(r => r.Title != "").Take(40).Select(r => $"{r.Title}: {r.Caption}"), ct);
            store.SaveEpisode(record, episode);
        }
        (record.Title, record.Caption) = (episode.Title, episode.FullCaption);

        Enter(record, StoryState.Recording);
        var clips = await voices.RecordAsync(episode, Path.Combine(folder, "voice"), ct);
        var timeline = TimelineBuilder.Build(episode, clips, options.Value.MinSeconds);
        var sound = Path.Combine(folder, "sound.wav");
        await mixer.MixAsync(episode, timeline, clips, sound, ct);
        record.Seconds = Math.Round(timeline.Duration, 1);

        Enter(record, StoryState.Rendering);
        await renderer.RenderAsync(episode, timeline, sound, store.Video(record), progress, ct);
        Enter(record, StoryState.Ready);
    }

    private void Enter(StoryRecord record, StoryState state)
    {
        (record.State, record.Error) = (state, null);
        store.Save(record);
    }
}
