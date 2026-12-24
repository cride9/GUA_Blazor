using System.Text.Json.Serialization;
using GUA_Blazor.Agent;

namespace GUA_Blazor.Chat;

/// <summary>A chat and everything in it. Answers arrive on another thread than the page draws on, so changes and copies are made under a lock.</summary>
public sealed class ChatSession
{
    private const int TitleLength = 48;

    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "New chat";
    public DateTimeOffset Updated { get; set; } = DateTimeOffset.Now;
    public List<ChatMessage> Messages { get; init; } = [];

    /// <summary>Made when the chat is first used.</summary>
    [JsonIgnore] public AgentService? Agent { get; set; }

    /// <summary>Set while an answer is being written.</summary>
    [JsonIgnore] public CancellationTokenSource? Running { get; set; }

    public void Add(ChatMessage message)
    {
        lock (this)
        {
            if (Messages.Count == 0 && message.Content != "") Title = message.Content.Length > TitleLength ? message.Content[..TitleLength].TrimEnd() + "…" : message.Content;
            Messages.Add(message);
        }
    }

    /// <summary>Puts what the agent does into the current answer. Each turn that says something new gets a bubble of its own.</summary>
    public void Apply(AgentEvent happened)
    {
        lock (this) Change(happened);
    }

    /// <summary>Adds a notice to the answer, for example why it broke off.</summary>
    public void Say(string text)
    {
        lock (this)
        {
            if (Messages.Count == 0 || Messages[^1].IsUser) Messages.Add(new ChatMessage());
            Messages[^1].Content += (Messages[^1].Content == "" ? "" : "\n\n") + text;
        }
    }

    public void RemoveEmpty()
    {
        lock (this) Messages.RemoveAll(m => m.IsEmpty);
    }

    /// <summary>A copy that is safe to draw or save while an answer is arriving.</summary>
    public ChatSession Snapshot()
    {
        lock (this) return new ChatSession { Id = Id, Title = Title, Updated = Updated, Messages = [.. Messages.Select(m => m.Copy())] };
    }

    private void Change(AgentEvent happened)
    {
        if (happened is AgentEvent.TurnEnded)
        {
            if (!string.IsNullOrWhiteSpace(Messages[^1].Content)) Messages.Add(new ChatMessage());
            return;
        }
        if (Messages[^1].IsUser) Messages.Add(new ChatMessage());
        var answer = Messages[^1];
        switch (happened)
        {
            case AgentEvent.Text text: answer.Content += text.Chunk; break;
            case AgentEvent.Question question: answer.Content += (answer.Content == "" ? "" : "\n\n") + question.Content; break;
            case AgentEvent.ToolCalled { Name: not (Toolbox.Stop or Toolbox.Ask) } tool: answer.ToolCalls.Add(new ToolCall(tool.Name, tool.Arguments)); break;
            case AgentEvent.Screenshot screenshot: answer.Screenshots.Add(screenshot.File); break;
            case AgentEvent.VoiceMessage voice: answer.VoiceFile = voice.File; break;
        }
    }
}
