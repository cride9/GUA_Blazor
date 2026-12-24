using System.Diagnostics;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace StoryStudio.Rendering;

/// <summary>A Chrome or Edge without a window, driven over its own debugging protocol. Needs nothing installed besides the browser.</summary>
public sealed class HeadlessBrowser : IAsyncDisposable
{
    private readonly Process _process;
    private readonly string _profile;
    private readonly ClientWebSocket _socket = new();
    private readonly MemoryStream _message = new();
    private readonly byte[] _buffer = new byte[1 << 16];
    private int _id;

    private HeadlessBrowser(Process process, string profile) => (_process, _profile) = (process, profile);

    public static async Task<HeadlessBrowser> OpenAsync(string page, string browserPath, string extraArguments, CancellationToken ct)
    {
        var profile = Directory.CreateTempSubdirectory("story-browser-").FullName;
        var info = new ProcessStartInfo(browserPath) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
        string[] arguments =
        [
            "--headless=new", "--remote-debugging-port=0", $"--user-data-dir={profile}", "--no-first-run", "--no-default-browser-check",
            "--allow-file-access-from-files", "--ignore-gpu-blocklist", "--disable-extensions", "--mute-audio",
            .. extraArguments.Split(' ', StringSplitOptions.RemoveEmptyEntries), new Uri(page).AbsoluteUri,
        ];
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        var process = Process.Start(info)!;
        process.BeginErrorReadLine(); process.BeginOutputReadLine(); // nobody reads these, but a full pipe would block the browser

        var browser = new HeadlessBrowser(process, profile);
        try { await browser.ConnectAsync(ct); return browser; }
        catch { await browser.DisposeAsync(); throw; }
    }

    /// <summary>Runs JavaScript in the page, waits for its promise, and returns its value.</summary>
    public async Task<JsonNode?> EvaluateAsync(string script, CancellationToken ct)
    {
        var id = ++_id;
        var request = JsonSerializer.SerializeToUtf8Bytes(new { id, method = "Runtime.evaluate", @params = new { expression = script, awaitPromise = true, returnByValue = true } });
        await _socket.SendAsync(request, WebSocketMessageType.Text, true, ct);
        while (true)
        {
            var reply = await ReceiveAsync(ct);
            if ((int?)reply["id"] != id) continue;
            var error = reply["error"]?["message"] ?? reply["result"]?["exceptionDetails"]?["exception"]?["description"];
            if (error is not null) throw new InvalidOperationException($"The renderer page failed: {error}");
            return reply["result"]?["result"]?["value"];
        }
    }

    private async Task ConnectAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            using var http = new HttpClient();
            var portFile = Path.Combine(_profile, "DevToolsActivePort");
            while (true)
            {
                if (_process.HasExited) throw new InvalidOperationException($"The browser closed right after starting (code {_process.ExitCode}).");
                if (await PageSocketAsync(http, portFile, timeout.Token) is { } address)
                {
                    await _socket.ConnectAsync(new Uri(address), timeout.Token);
                    return;
                }
                await Task.Delay(100, timeout.Token);
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new TimeoutException("The browser did not start within 30 seconds."); }
    }

    private static async Task<string?> PageSocketAsync(HttpClient http, string portFile, CancellationToken ct)
    {
        try
        {
            var port = (await File.ReadAllLinesAsync(portFile, ct)).FirstOrDefault();
            var pages = JsonNode.Parse(await http.GetStringAsync($"http://127.0.0.1:{port}/json/list", ct))!.AsArray();
            return (string?)pages.FirstOrDefault(p => (string?)p!["type"] == "page")?["webSocketDebuggerUrl"];
        }
        catch (Exception e) when (e is IOException or HttpRequestException) { return null; } // still starting
    }

    private async Task<JsonNode> ReceiveAsync(CancellationToken ct)
    {
        _message.SetLength(0);
        WebSocketReceiveResult part;
        do
        {
            part = await _socket.ReceiveAsync(_buffer, ct);
            if (part.MessageType == WebSocketMessageType.Close) throw new InvalidOperationException("The browser closed while rendering.");
            _message.Write(_buffer, 0, part.Count);
        } while (!part.EndOfMessage);
        return JsonNode.Parse(_message.GetBuffer().AsSpan(0, (int)_message.Length))!;
    }

    public async ValueTask DisposeAsync()
    {
        _socket.Dispose();
        try { _process.Kill(entireProcessTree: true); await _process.WaitForExitAsync(); } catch (InvalidOperationException) { /* already gone */ }
        _process.Dispose();
        try { Directory.Delete(_profile, recursive: true); } catch (IOException) { /* Windows may hold a file a moment longer; it is in the temp folder */ } catch (UnauthorizedAccessException) { }
    }
}
