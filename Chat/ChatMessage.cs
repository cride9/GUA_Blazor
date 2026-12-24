namespace GUA_Blazor.Chat;

public sealed record ToolCall(string Name, string Arguments);

/// <summary>One bubble in a chat.</summary>
public sealed class ChatMessage
{
    public bool IsUser { get; init; }
    public string Content { get; set; } = "";
    public List<string> Attachments { get; init; } = [];
    public List<ToolCall> ToolCalls { get; init; } = [];
    public List<string> Screenshots { get; init; } = [];
    public string? VoiceFile { get; set; }

    public ChatMessage Copy() => new()
    {
        IsUser = IsUser, Content = Content, Attachments = [.. Attachments], ToolCalls = [.. ToolCalls], Screenshots = [.. Screenshots], VoiceFile = VoiceFile,
    };

    public bool IsEmpty => string.IsNullOrWhiteSpace(Content) && Attachments.Count + ToolCalls.Count + Screenshots.Count == 0 && VoiceFile is null;
}
