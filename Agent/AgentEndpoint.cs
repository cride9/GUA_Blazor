using System.Text.Json;

namespace GUA_Blazor.Agent;

/// <summary>Lets other programs give the agent a task. Answers with server-sent events, the last one is [DONE].</summary>
public static class AgentEndpoint
{
    public sealed record Request(string Message);

    public static async Task RunAsync(HttpContext context, AgentSettings settings, ILogger<AgentService> log)
    {
        // The agent can run commands. Insisting on JSON stops web pages from calling this behind the person's back:
        // browsers ask first before they send JSON to another site, and nobody here says yes.
        if (!context.Request.HasJsonContentType()) { context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType; return; }
        if (await context.Request.ReadFromJsonAsync<Request>() is not { Message.Length: > 0 } request) { context.Response.StatusCode = StatusCodes.Status400BadRequest; return; }

        var ct = context.RequestAborted;
        context.Response.ContentType = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache";

        // The agent reports from one thread at a time, but does not wait. The lines are sent in order, one after the other.
        var sending = Task.CompletedTask;
        void Send(string data) => sending = sending.ContinueWith(async _ => { await context.Response.WriteAsync($"data: {data}\n\n", ct); await context.Response.Body.FlushAsync(ct); }, ct).Unwrap();

        using var agent = new AgentService(Guid.NewGuid().ToString("N"), settings, log);
        await agent.RunAsync(request.Message, [], happened => { if (Line(happened) is { } line) Send(JsonSerializer.Serialize(line)); }, ct);
        Send("[DONE]");
        await sending;
    }

    /// <summary>The text format this endpoint has always used.</summary>
    private static string? Line(AgentEvent happened) => happened switch
    {
        AgentEvent.Text text => text.Chunk,
        AgentEvent.Question question => question.Content,
        AgentEvent.ToolCalled tool => $"//TOOLCALL\n{JsonSerializer.Serialize(new { name = tool.Name, arguments = tool.Arguments })}\n//TOOLCALL_END",
        AgentEvent.VoiceMessage voice => $"[VOICE_MESSAGE_SENT] {voice.File}\n",
        AgentEvent.Screenshot screenshot => $"//SCREENSHOT_FILE\n{screenshot.File}\n//SCREENSHOT_FILE_END",
        _ => null,
    };
}
