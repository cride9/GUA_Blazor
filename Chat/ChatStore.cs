using System.Collections.Concurrent;
using System.Text.Json;
using GUA_Blazor.Tools;

namespace GUA_Blazor.Chat;

/// <summary>Keeps the chats on disk, so a refresh or restart loses nothing.</summary>
public sealed class ChatStore(ILogger<ChatStore> log)
{
    private readonly Lazy<ConcurrentDictionary<string, ChatSession>> _chats = new(() => Load(log));

    public IReadOnlyList<ChatSession> All => [.. _chats.Value.Values.OrderByDescending(c => c.Updated)];

    /// <summary>A chat is only kept once something was said in it.</summary>
    public void Save(ChatSession chat)
    {
        chat.Updated = DateTimeOffset.Now;
        _chats.Value[chat.Id] = chat;
        var file = FileOf(chat.Id);
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(chat.Snapshot()));
        File.Move(file + ".tmp", file, overwrite: true);
    }

    /// <summary>Removes the chat and its files.</summary>
    public void Delete(ChatSession chat)
    {
        chat.Running?.Cancel();
        chat.Agent?.Dispose();
        _chats.Value.TryRemove(chat.Id, out _);
        Directory.Delete(SessionFolders.Of(chat.Id), recursive: true);
    }

    private static string FileOf(string id) => Path.Combine(SessionFolders.Of(id), "chat.json");

    private static ConcurrentDictionary<string, ChatSession> Load(ILogger log)
    {
        var chats = new ConcurrentDictionary<string, ChatSession>();
        if (!Directory.Exists(SessionFolders.Root)) return chats;
        foreach (var file in Directory.EnumerateDirectories(SessionFolders.Root).Select(d => Path.Combine(d, "chat.json")).Where(File.Exists))
        {
            try { if (JsonSerializer.Deserialize<ChatSession>(File.ReadAllText(file)) is { } chat) chats[chat.Id] = chat; }
            catch (Exception e) when (e is JsonException or IOException) { log.LogWarning(e, "Could not read {File}", file); }
        }
        return chats;
    }
}
