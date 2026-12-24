using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using StoryStudio.Models;
using StoryStudio.Saga;

namespace StoryStudio;

/// <summary>Keeps every story in a folder of its own, so nothing is lost when the app closes.</summary>
public sealed class StoryStore
{
    private readonly ConcurrentDictionary<string, StoryRecord> _records = new();
    private readonly string _root;
    private readonly Lock _writing = new();

    public StoryStore(IOptions<StudioOptions> options, IHostEnvironment environment)
    {
        _root = Path.GetFullPath(options.Value.DataFolder, environment.ContentRootPath);
        Directory.CreateDirectory(_root);
        foreach (var file in Directory.EnumerateFiles(_root, "story.json", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 1 }))
            if (Read<StoryRecord>(file) is { Id: not "" } record) _records[record.Id] = record;
    }

    public event Action? Changed;

    public IReadOnlyList<StoryRecord> All => [.. _records.Values.OrderByDescending(r => r.Created)];
    public StoryRecord? Find(string id) => _records.GetValueOrDefault(id);
    public string Folder(StoryRecord record) => Path.Combine(_root, record.Id);
    public string Video(StoryRecord record) => Path.Combine(Folder(record), "video.mp4");

    public StoryRecord Add(string wish, bool continues)
    {
        var record = new StoryRecord { Id = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..4]}", Wish = wish.Trim(), Continues = continues };
        Directory.CreateDirectory(Folder(record));
        _records[record.Id] = record;
        Save(record);
        return record;
    }

    public void Save(StoryRecord record)
    {
        Write(Path.Combine(Folder(record), "story.json"), record);
        Changed?.Invoke();
    }

    public Episode? Episode(StoryRecord record) => Read<Episode>(EpisodeFile(record));
    public void SaveEpisode(StoryRecord record, Episode episode) => Write(EpisodeFile(record), episode);
    public Chapter? Chapter(StoryRecord record) => Read<Chapter>(ChapterFile(record));
    public void SaveChapter(StoryRecord record, Chapter chapter) => Write(ChapterFile(record), chapter);
    private string ChapterFile(StoryRecord record) => Path.Combine(Folder(record), "chapter.json");
    private string EpisodeFile(StoryRecord record) => Path.Combine(Folder(record), "episode.json");

    private void Write<T>(string file, T value)
    {
        lock (_writing)
        {
            File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(value, Json.Options));
            File.Move(file + ".tmp", file, overwrite: true); // a crash halfway never leaves a broken file
        }
    }

    private static T? Read<T>(string file) where T : class
    {
        try { return File.Exists(file) ? JsonSerializer.Deserialize<T>(File.ReadAllText(file), Json.Options) : null; }
        catch (JsonException) { return null; }
    }
}
