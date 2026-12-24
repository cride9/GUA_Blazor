namespace GUA_Blazor.Agent;

/// <summary>What happens while the model answers, in order.</summary>
public abstract record AgentEvent
{
    public sealed record Text(string Chunk) : AgentEvent;
    public sealed record ToolCalled(string Name, string Arguments) : AgentEvent;
    public sealed record VoiceMessage(string File) : AgentEvent;
    public sealed record Screenshot(string File) : AgentEvent;
    public sealed record Question(string Content) : AgentEvent;
    public sealed record TurnEnded : AgentEvent;
}
