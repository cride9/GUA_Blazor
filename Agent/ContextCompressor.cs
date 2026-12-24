using System.Text.RegularExpressions;
using LlmTornado.Chat;
using LlmTornado.Code;

namespace GUA_Blazor.Agent;

/// <summary>
/// Keeps a long conversation inside the model's memory: first old pictures go, then the model itself sums up the older messages.
/// </summary>
/// <param name="summarize">Asks the model for a summary of the given text.</param>
public sealed partial class ContextCompressor(int compactAt, Func<string, CancellationToken, Task<string?>> summarize, ILogger log)
{
    private const int KeepMessages = 4, KeepImages = 2, TokensPerImage = 1500, LongestMessage = 4000;

    /// <returns>The shorter history, or null when it still fits as it is.</returns>
    public async Task<List<ChatMessage>?> CompressAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct)
    {
        if (Tokens(messages) <= compactAt * 2 / 3) return null;
        var shorter = DropOldImages(messages);
        if (Tokens(shorter) <= compactAt) return shorter;

        // A tool result has to stay behind the call it answers, so the kept part never starts with one.
        var keepFrom = Math.Max(1, shorter.Count - KeepMessages);
        while (keepFrom > 1 && shorter[keepFrom].Role == ChatMessageRoles.Tool) keepFrom--;
        var old = shorter[1..keepFrom];
        if (old.Count == 0) return shorter;

        string? summary = null;
        try { summary = await summarize(string.Join("\n\n", old.Select(Describe)), ct); }
        catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "Summing up the conversation failed. The oldest part is dropped instead."); }
        var note = new ChatMessage(ChatMessageRoles.User, $"=== Summary of the conversation so far ===\n{(string.IsNullOrWhiteSpace(summary) ? "(Older messages were removed to save space.)" : summary)}") { Name = "context_summary" };
        log.LogInformation("Compressed {Count} messages", old.Count);
        return [shorter[0], note, .. shorter[keepFrom..]];
    }

    private static int Tokens(IEnumerable<ChatMessage> messages) => messages.Sum(m => 4 + (m.Parts is { } parts
        ? parts.Sum(p => IsImage(p) ? TokensPerImage : (p.Text?.Length ?? 0) / 4)
        : (m.Content?.Length ?? 0) / 4));

    private static List<ChatMessage> DropOldImages(IReadOnlyList<ChatMessage> messages)
    {
        var withImages = messages.Where(m => m.Parts?.Any(IsImage) == true).ToList();
        var strip = withImages.SkipLast(KeepImages).ToHashSet();
        return [.. messages.Select(m => strip.Contains(m)
            ? new ChatMessage(m.Role ?? ChatMessageRoles.User, string.Join("\n", m.Parts!.Where(p => !IsImage(p)).Select(p => p.Text).Append("[Image removed to save space]"))) { Name = m.Name }
            : m)];
    }

    private static string Describe(ChatMessage message)
    {
        var text = message.Parts is { } parts ? string.Join("\n", parts.Where(p => !IsImage(p)).Select(p => p.Text)) : ImageData().Replace(message.Content ?? "", "[image]");
        return $"{message.Role}: {(text.Length > LongestMessage ? text[..LongestMessage] + " [...]" : text)}";
    }

    private static bool IsImage(ChatMessagePart part) => part.Image is not null || part.Text?.StartsWith("data:image/") == true;

    [GeneratedRegex(@"data:image/[^;]+;base64,[A-Za-z0-9+/=]+")]
    private static partial Regex ImageData();
}
