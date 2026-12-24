using GUA_Blazor.Tools;
using GUA_Blazor.Tools.Web;
using LlmTornado.Chat;
using LlmTornado.ChatFunctions;
using LlmTornado.Code;
using LlmTornado.Common;
using LlmTornado.Images;

namespace GUA_Blazor.Agent;

/// <summary>Carries out the tool calls of the model and puts the results into the conversation.</summary>
public sealed class ToolRunner(Toolbox toolbox, string sessionId, bool supportsImages, ILogger log)
{
    private const string VoiceMarker = "[VOICE_MESSAGE_SENT]";
    private bool _supportsImages = supportsImages;
    private int _screenshots;

    /// <summary>Set when the model finished or waits for the person.</summary>
    public bool Stopped { get; private set; }

    public void Reset() => Stopped = false;

    public async Task RunAsync(IEnumerable<FunctionCall> calls, Conversation conversation, Action<AgentEvent> report)
    {
        foreach (var call in calls)
        {
            report(new AgentEvent.ToolCalled(call.Name, call.Arguments ?? "{}"));
            if (toolbox.Find(call.Name) is not { } tool)
            {
                call.Result = new FunctionResult(call, $"There is no tool called '{call.Name}'.", false);
                continue;
            }
            try
            {
                var result = await tool.ExecuteFunctionAsync(call);
                call.Result = new FunctionResult(call, result is BrowserUseOutput page ? await ShowPageAsync(page, conversation, report) : result, null);
                Notice(call.Name, result as string, report);
            }
            catch (Exception e)
            {
                log.LogWarning(e, "Tool {Tool} failed", call.Name);
                call.Result = new FunctionResult(call, e.Message, false); // the model reads this and tries something else
            }
        }
    }

    /// <summary>The server refused a picture, so stop sending them.</summary>
    public bool TurnOffImages(Exception error)
    {
        if (!_supportsImages || !(error.Message.Contains("image input is not supported") || error.Message.Contains("mmproj"))) return false;
        log.LogWarning("The model cannot read images. Screenshots are no longer sent to it.");
        _supportsImages = false;
        return true;
    }

    private void Notice(string tool, string? result, Action<AgentEvent> report)
    {
        if (tool == Toolbox.Stop) Stopped = true;
        if (result is null) return;
        if (tool == Toolbox.Ask) { Stopped = true; report(new AgentEvent.Question(result[(result.IndexOf(':') + 1)..].Trim())); }
        if (result.StartsWith(VoiceMarker)) report(new AgentEvent.VoiceMessage(result[VoiceMarker.Length..].Trim()));
    }

    private async Task<string> ShowPageAsync(BrowserUseOutput output, Conversation conversation, Action<AgentEvent> report)
    {
        if (output.BrowserState?.ScreenshotBase64 is { Length: > 0 } picture)
        {
            conversation.AppendMessage(new ChatMessage(ChatMessageRoles.User, _supportsImages
                ? [new ChatMessagePart(picture, ImageDetail.Auto), new ChatMessagePart("[Browser state screenshot attached. You can use this to inform your next actions.]")]
                : [new ChatMessagePart("[Browser screenshot taken but the model is text-only. Use vision_detect to analyze the page visually, or extract_content for text.]")]) { Name = "agent_helper" });

            var file = Path.Combine(SessionFolders.Screenshots(sessionId), $"{DateTime.Now:HHmmss}-{++_screenshots}.jpg");
            await File.WriteAllBytesAsync(file, Convert.FromBase64String(picture[(picture.IndexOf(',') + 1)..]));
            report(new AgentEvent.Screenshot(file));
        }
        return $"""
            [RESULT]: {output.ActionResult}
            [INTERACTIVE ELEMENTS]: {output.BrowserState?.InteractiveElements ?? "No clickables try extracting"}
            [INSTRUCTIONS]: {output.BrowserState?.Instructions ?? "No instructions"}
            """;
    }
}
