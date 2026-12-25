using System.Diagnostics;

namespace StoryStudio.Setup;

/// <summary>A server on this computer: finds out whether one is running, and starts it otherwise.</summary>
internal sealed class LocalServer(string name, string url, string checkPath, HttpClient http, ChildProcesses processes)
{
    private static readonly TimeSpan LongestStart = TimeSpan.FromMinutes(15); // a big model from a slow disk
    private Process? _process;
    private Func<Process>? _start;

    public Uri Url { get; } = new(url);

    /// <summary>True when this app started it, false when it was running before or is somewhere else.</summary>
    public bool IsOurs => _process is not null;

    public async Task<bool> AnswersAsync(CancellationToken ct) => await GetAsync(checkPath, ct) is not null;

    public Task StartAsync(string program, IEnumerable<string> arguments, IReadOnlyDictionary<string, string>? environment, CancellationToken ct)
    {
        _start = () => processes.Start(program, arguments, name, environment);
        return RunAsync(ct);
    }

    /// <summary>Starts it again if it has crashed.</summary>
    public Task KeepAliveAsync(CancellationToken ct) => _process is { HasExited: true } ? RunAsync(ct) : Task.CompletedTask;

    /// <summary>The answer to a GET request, or null when there is none.</summary>
    public async Task<string?> GetAsync(string path, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var response = await http.GetAsync(new Uri(Url, path), limit.Token);
            return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(limit.Token) : null;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException && !ct.IsCancellationRequested) { return null; }
    }

    private async Task RunAsync(CancellationToken ct)
    {
        _process = _start!();
        for (var waited = Stopwatch.StartNew(); !await AnswersAsync(ct); await Task.Delay(500, ct))
        {
            if (_process.HasExited) throw new InvalidOperationException($"It stopped right after the start. {processes.LastWords(name)}");
            if (waited.Elapsed > LongestStart) throw new TimeoutException($"It did not get ready in {LongestStart.TotalMinutes:0} minutes. {processes.LastWords(name)}");
        }
    }
}
