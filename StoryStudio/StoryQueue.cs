using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoryStudio.Models;
using StoryStudio.Publishing;
using StoryStudio.Setup;

namespace StoryStudio;

/// <summary>Works through the stories one at a time, and on its own orders the daily number of new ones.</summary>
public sealed class StoryQueue(StoryStore store, StoryPipeline pipeline, StudioSetup setup, InstagramPublisher instagram, IOptions<StudioOptions> options, ILogger<StoryQueue> log) : BackgroundService
{
    private readonly Channel<StoryRecord> _waiting = Channel.CreateUnbounded<StoryRecord>();

    /// <summary>How far the current render is, 0 to 1.</summary>
    public double Progress { get; private set; }
    public event Action? ProgressChanged;

    /// <param name="continues">Go on with the series. Otherwise the story stands alone.</param>
    public void Order(string wish, bool continues) => Enqueue(store.Add(wish, continues));

    public void Retry(StoryRecord record) => Enqueue(record);

    /// <summary>Posts an approved video. Errors end up on the record, where the person sees them.</summary>
    public async Task PublishAsync(StoryRecord record, CancellationToken ct = default)
    {
        try
        {
            Set(record, StoryState.Publishing);
            record.InstagramId = await instagram.PublishAsync(store.Video(record), record.Caption, ct);
            Set(record, StoryState.Published);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Publishing {Story} failed", record.Id);
            Set(record, StoryState.Ready, e.Message);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        foreach (var record in store.All.Reverse().Where(r => r.IsWorking)) // cut off when the app last closed
            if (record.State == StoryState.Publishing) Set(record, StoryState.Ready, "The app closed while posting. Check Instagram before you post it again.");
            else Enqueue(record);

        await Task.WhenAll(WorkAsync(stopping), OrderDailyAsync(stopping));
    }

    private async Task WorkAsync(CancellationToken ct)
    {
        await foreach (var record in _waiting.Reader.ReadAllAsync(ct))
        {
            try
            {
                Report(0);
                await setup.ReadyAsync(ct);
                await pipeline.MakeAsync(record, new DirectProgress(Report), ct);
                if (options.Value.AutoPublish && options.Value.Instagram.IsConfigured) await PublishAsync(record, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception e)
            {
                log.LogError(e, "Story {Story} failed", record.Id);
                Set(record, StoryState.Failed, e.Message);
            }
        }
    }

    private async Task OrderDailyAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
        do
        {
            var today = store.All.Count(r => r.Created.LocalDateTime.Date == DateTime.Today);
            var due = Math.Ceiling(options.Value.VideosPerDay * DateTime.Now.TimeOfDay.TotalDays); // spread over the day
            if (today < due && !store.All.Any(r => r.IsWorking)) Order("", continues: true);
        } while (await timer.WaitForNextTickAsync(ct));
    }

    private void Enqueue(StoryRecord record)
    {
        Set(record, StoryState.Waiting);
        _waiting.Writer.TryWrite(record);
    }

    private void Set(StoryRecord record, StoryState state, string? error = null)
    {
        (record.State, record.Error) = (state, error);
        store.Save(record);
    }

    private void Report(double progress)
    {
        if (progress != 0 && progress != 1 && progress - Progress < 0.01) return;
        Progress = progress;
        ProgressChanged?.Invoke();
    }

    /// <summary>Unlike Progress&lt;T&gt;, reports in order on the calling thread.</summary>
    private sealed class DirectProgress(Action<double> report) : IProgress<double>
    {
        public void Report(double value) => report(value);
    }
}
