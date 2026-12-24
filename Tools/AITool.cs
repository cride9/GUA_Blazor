using System.Text.Json;
using LlmTornado.ChatFunctions;
using LlmTornado.Common;

namespace GUA_Blazor.Tools;

/// <summary>A tool whose arguments arrive as <typeparamref name="T"/>. Override Execute, or ExecuteAsync for work that waits.</summary>
public abstract class AITool<T>(string sessionId = "global") : IAITool
{
    // Models write snake_case, and property names without an attribute must still be found.
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    protected string SessionId { get; } = sessionId;
    protected string WorkPath => SessionFolders.Work(SessionId);

    public Task<object?> ExecuteFunctionAsync(FunctionCall fn)
    {
        var json = string.IsNullOrWhiteSpace(fn.Arguments) ? "{}" : fn.Arguments;
        return ExecuteAsync(JsonSerializer.Deserialize<T>(json, Options) ?? throw new ArgumentException("The tool was called without arguments."));
    }

    protected virtual Task<object?> ExecuteAsync(T args) => Task.Run(() => Execute(args));

    protected virtual object? Execute(T args) => throw new NotImplementedException($"{GetType().Name} overrides neither Execute nor ExecuteAsync.");

    public abstract ToolFunction GetToolFunction();
}
