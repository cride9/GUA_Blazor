namespace GUA_Blazor.Agent;

/// <summary>Where the language model runs and how much it is given. Read from the GUA_* environment variables.</summary>
public sealed record AgentSettings(string Endpoint, string ApiKey, string Model, int MaxTokens, bool SupportsImages, int CompactAt)
{
    public static AgentSettings FromEnvironment() => new(
        Read("GUA_API_ENDPOINT", "http://localhost:8080/"),
        Read("GUA_API_KEY", "not-needed"),
        Read("GUA_MODEL", "deepseek-chat"),
        int.TryParse(Environment.GetEnvironmentVariable("GUA_MAX_TOKENS"), out var tokens) ? tokens : 4096,
        Read("GUA_SUPPORTS_IMAGES", "false").Equals("true", StringComparison.OrdinalIgnoreCase),
        int.TryParse(Environment.GetEnvironmentVariable("GUA_COMPACT_AT"), out var limit) ? limit : 30_000);

    public bool IsQwen => Model.Contains("qwen", StringComparison.OrdinalIgnoreCase);

    /// <summary>Small models get fewer tools, fewer turns and shorter instructions.</summary>
    public bool IsSlim => IsQwen || new[] { "lfm", "tool", "slim" }.Any(n => Model.Contains(n, StringComparison.OrdinalIgnoreCase));

    public int MaxTurns => IsSlim ? 20 : 50;

    /// <summary>Qwen3 models skip their reasoning when a message starts like this.</summary>
    public string Prepare(string text) => IsQwen ? "/nothink\n" + text : text;

    private static string Read(string name, string fallback) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : fallback;
}
