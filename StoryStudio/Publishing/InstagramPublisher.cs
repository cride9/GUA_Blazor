using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace StoryStudio.Publishing;

/// <summary>Posts a video as a reel through Instagram's official API. Needs a professional account.</summary>
public sealed class InstagramPublisher(HttpClient http, IOptions<StudioOptions> options)
{
    private static readonly TimeSpan Between = TimeSpan.FromSeconds(10), GiveUp = TimeSpan.FromMinutes(10);
    private InstagramOptions Settings => options.Value.Instagram;

    /// <returns>The id of the new post.</returns>
    public async Task<string> PublishAsync(string video, string caption, CancellationToken ct)
    {
        if (!Settings.IsConfigured) throw new InvalidOperationException("Instagram is not set up. Fill in StoryStudio:Instagram:AccountId and AccessToken.");
        var container = await PostAsync($"{Settings.AccountId}/media", ct, ("media_type", "REELS"), ("upload_type", "resumable"), ("caption", caption));
        var id = Text(container, "id");
        await UploadAsync(Text(container, "uri"), video, ct);
        await WaitUntilProcessedAsync(id, ct);
        return Text(await PostAsync($"{Settings.AccountId}/media_publish", ct, ("creation_id", id)), "id");
    }

    private async Task UploadAsync(string address, string video, CancellationToken ct)
    {
        await using var file = File.OpenRead(video);
        using var request = new HttpRequestMessage(HttpMethod.Post, address) { Content = new StreamContent(file) };
        request.Headers.TryAddWithoutValidation("Authorization", $"OAuth {Settings.AccessToken}");
        request.Headers.Add("offset", "0");
        request.Headers.Add("file_size", $"{file.Length}");
        await SendAsync(request, ct);
    }

    private async Task WaitUntilProcessedAsync(string id, CancellationToken ct)
    {
        for (var until = DateTime.UtcNow + GiveUp; DateTime.UtcNow < until; await Task.Delay(Between, ct))
        {
            using var request = Authorized(HttpMethod.Get, $"{id}?fields=status_code,status");
            var state = await SendAsync(request, ct);
            switch ((string?)state["status_code"])
            {
                case "FINISHED": return;
                case "ERROR" or "EXPIRED": throw new InvalidOperationException($"Instagram refused the video: {state["status"]}");
            }
        }
        throw new TimeoutException("Instagram did not finish processing the video in 10 minutes.");
    }

    private async Task<JsonNode> PostAsync(string path, CancellationToken ct, params (string Key, string Value)[] fields)
    {
        using var request = Authorized(HttpMethod.Post, path);
        request.Content = new FormUrlEncodedContent(fields.Select(f => KeyValuePair.Create(f.Key, f.Value)));
        return await SendAsync(request, ct);
    }

    private HttpRequestMessage Authorized(HttpMethod method, string path) =>
        new(method, $"{Settings.Host.TrimEnd('/')}/{path}") { Headers = { Authorization = new AuthenticationHeaderValue("Bearer", Settings.AccessToken) } };

    private async Task<JsonNode> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using var response = await http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Instagram answered {(int)response.StatusCode}: {body}");
        return JsonNode.Parse(body)!;
    }

    private static string Text(JsonNode node, string key) => (string?)node[key] ?? throw new InvalidOperationException($"Instagram's answer has no '{key}'.");
}
