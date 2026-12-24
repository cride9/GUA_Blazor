using GUA_Blazor.Models;
using LlmTornado;
using LlmTornado.Chat;
using LlmTornado.ChatFunctions;
using LlmTornado.Code;
using LlmTornado.Common;

namespace GUA_Blazor.Agent;

/// <summary>Talks to the model for one chat: a plain answer, or a loop in which it uses tools until it is done.</summary>
public sealed class AgentService : IDisposable
{
    private const int IdleLimit = 5, UrgentTurns = 3;
    private const string SummaryInstruction = "Sum up this conversation between a person and an AI agent for the agent itself. Keep the goal, decisions, file paths, results and open steps. At most 500 words.";

    private readonly string _sessionId;
    private readonly AgentSettings _settings;
    private readonly TornadoApi _api;
    private readonly Toolbox _toolbox;
    private readonly ToolRunner _runner;
    private readonly ContextCompressor _compressor;
    private readonly ILogger _log;
    private List<ChatMessage> _history;

    /// <param name="earlier">Messages of a chat that was opened again.</param>
    public AgentService(string sessionId, AgentSettings settings, ILogger log, IEnumerable<(bool FromUser, string Text)>? earlier = null)
    {
        (_sessionId, _settings, _log) = (sessionId, settings, log);
        _api = new TornadoApi(new Uri(settings.Endpoint), settings.ApiKey);
        _toolbox = new Toolbox(sessionId, settings.IsSlim);
        _runner = new ToolRunner(_toolbox, sessionId, settings.SupportsImages, log);
        _compressor = new ContextCompressor(settings.CompactAt, SummarizeAsync, log);
        _history = [.. (earlier ?? []).Where(m => m.Text != "").Select(m => new ChatMessage(m.FromUser ? ChatMessageRoles.User : ChatMessageRoles.Assistant, m.Text))];
    }

    /// <summary>One answer without tools.</summary>
    public async Task ChatAsync(string message, IReadOnlyList<string> files, Action<AgentEvent> report, CancellationToken ct)
    {
        var conversation = Start(Instructions.BasicInstruction, useTools: false);
        conversation.AppendMessage(new ChatMessage(ChatMessageRoles.User, AttachmentReader.Read(message, files)));
        try { await conversation.StreamResponseRich(new ChatStreamEventHandler { MessageTokenHandler = chunk => Report(report, chunk) }, ct); }
        finally { Remember(conversation); }
    }

    /// <summary>Works on the task with tools until the model says it is done, asks something, or runs out of turns.</summary>
    public async Task RunAsync(string message, IReadOnlyList<string> files, Action<AgentEvent> report, CancellationToken ct)
    {
        _runner.Reset();
        var conversation = Start(_settings.IsSlim ? Instructions.SlimAgentInstruction : Instructions.AgentInstruction, useTools: true);
        conversation.AppendMessage(new ChatMessage(ChatMessageRoles.User, AttachmentReader.Read(_settings.Prepare(message), files)));
        var idle = 0;
        try
        {
            for (var turn = 0; turn < _settings.MaxTurns && !_runner.Stopped && idle < IdleLimit; turn++)
            {
                ct.ThrowIfCancellationRequested();
                if (turn > 0 && conversation.Messages.LastOrDefault()?.Role != ChatMessageRoles.Tool) conversation.AppendUserInputWithName("agent_helper", _settings.Prepare(Nudge(turn)));

                var before = conversation.Messages.Count;
                await StreamAsync(conversation, report, ct);
                idle = conversation.Messages.Skip(before).Any(m => m.Role == ChatMessageRoles.Tool) ? 0 : idle + 1;

                if (await _compressor.CompressAsync(conversation.Messages, ct) is { } shorter) conversation = Create(shorter, useTools: true);
                report(new AgentEvent.TurnEnded());
            }
            if (idle >= IdleLimit) _log.LogInformation("Stopped after {Count} turns without a tool call", idle);
        }
        finally { Remember(conversation); }
    }

    public void Dispose() => _toolbox.Dispose();

    private async Task StreamAsync(Conversation conversation, Action<AgentEvent> report, CancellationToken ct)
    {
        var handler = new ChatStreamEventHandler
        {
            MessageTokenHandler = chunk => Report(report, chunk),
            FunctionCallHandler = async calls => await _runner.RunAsync(calls, conversation, report),
        };
        try { await conversation.StreamResponseRich(handler, ct); }
        catch (Exception e) when (_runner.TurnOffImages(e)) { /* the next turn goes on without pictures */ }
    }

    private string Nudge(int turn)
    {
        var (position, left) = ($"[Turn {turn + 1}/{_settings.MaxTurns}]", _settings.MaxTurns - turn);
        if (left <= UrgentTurns) return $"{position} URGENT: Only {left} turns left. Wrap up and call stop_loop now.";
        var plan = PlanNotes.Read(_sessionId);
        return plan == "" ? $"{position} Continue your task. Call stop_loop when done." : $"{position}\n{plan}\nWork on the next unchecked step. Call stop_loop when done.";
    }

    private Conversation Start(string instruction, bool useTools) => Create([new ChatMessage(ChatMessageRoles.System, instruction), .. _history], useTools);

    private Conversation Create(List<ChatMessage> messages, bool useTools) => _api.Chat.CreateConversation(new ChatRequest
    {
        Messages = messages,
        Model = _settings.Model,
        MaxTokens = _settings.MaxTokens,
        Tools = useTools ? _toolbox.Describe() : null,
        ToolChoice = useTools ? OutboundToolChoice.Required : OutboundToolChoice.None,
        ParallelToolCalls = useTools ? false : null,
        InvokeClrToolsAutomatically = false,
    });

    private async Task<string?> SummarizeAsync(string text, CancellationToken ct)
    {
        var conversation = Create([new ChatMessage(ChatMessageRoles.System, SummaryInstruction), new ChatMessage(ChatMessageRoles.User, _settings.Prepare(text))], useTools: false);
        return await conversation.GetResponse(ct);
    }

    private void Remember(Conversation conversation) => _history = [.. conversation.Messages.Where(m => m.Role != ChatMessageRoles.System)];

    private static ValueTask Report(Action<AgentEvent> report, string? chunk)
    {
        if (!string.IsNullOrEmpty(chunk)) report(new AgentEvent.Text(chunk));
        return ValueTask.CompletedTask;
    }
}
