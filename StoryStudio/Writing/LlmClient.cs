using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace StoryStudio.Writing;

/// <summary>Asks an OpenAI-compatible server (llama.cpp) for answers that follow a JSON schema.</summary>
public sealed class LlmClient(HttpClient http, IOptions<StudioOptions> options)
{
    private const int Attempts = 3;

    public async Task<T> AskAsync<T>(string instructions, string request, JsonObject schema, double temperature, CancellationToken ct)
    {
        var settings = options.Value;
        for (var attempt = 1; ; attempt++)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, $"{settings.LlmUrl.TrimEnd('/')}/v1/chat/completions")
            {
                Content = JsonContent.Create(new
                {
                    model = settings.LlmModel,
                    temperature,
                    messages = new[] { new { role = "system", content = instructions }, new { role = "user", content = request } },
                    response_format = new { type = "json_schema", json_schema = new { name = "answer", strict = true, schema } },
                    chat_template_kwargs = new { enable_thinking = false },
                }),
            };
            if (settings.LlmApiKey != "") message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.LlmApiKey);

            using var response = await http.SendAsync(message, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"The language model server answered {(int)response.StatusCode}: {body}");
            try
            {
                var text = (string?)JsonNode.Parse(body)?["choices"]?[0]?["message"]?["content"] ?? throw new JsonException("The answer was empty.");
                return JsonSerializer.Deserialize<T>(text, Json.Options) ?? throw new JsonException("The answer was null.");
            }
            catch (JsonException) when (attempt < Attempts) { /* usually an answer that was cut off: ask again */ }
        }
    }
}
