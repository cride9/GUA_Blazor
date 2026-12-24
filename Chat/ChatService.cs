using GUA_Blazor.Agent;

namespace GUA_Blazor.Chat;

/// <summary>Sends a message and fills in the answer as it arrives.</summary>
public sealed class ChatService(ChatStore store, AgentSettings settings, ILogger<AgentService> log)
{
    /// <param name="changed">Called whenever there is something new to show.</param>
    public async Task SendAsync(ChatSession chat, string text, IReadOnlyList<string> files, bool useAgent, Action changed)
    {
        if (chat.Running is not null) return;
        using var running = chat.Running = new CancellationTokenSource();
        chat.Agent ??= new AgentService(chat.Id, settings, log, chat.Messages.Select(m => (m.IsUser, m.Content)).ToList());
        chat.Add(new ChatMessage { IsUser = true, Content = text, Attachments = [.. files] });
        store.Save(chat);
        changed();

        void Report(AgentEvent happened) { chat.Apply(happened); changed(); }
        try
        {
            if (useAgent) await chat.Agent.RunAsync(text, files, Report, running.Token);
            else await chat.Agent.ChatAsync(text, files, Report, running.Token);
        }
        catch (OperationCanceledException) when (running.IsCancellationRequested) { chat.Say("_Stopped._"); }
        catch (Exception e)
        {
            log.LogError(e, "The answer failed");
            chat.Say($"**The model could not answer.** {e.Message}\n\nIs the server at `{settings.Endpoint}` running?");
        }
        finally
        {
            chat.Running = null;
            chat.RemoveEmpty();
            store.Save(chat);
            changed();
        }
    }
}
