using System.Text.Json.Nodes;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace StoryStudio.Setup;

public enum SetupState { Waiting, Working, Done, Failed }

/// <summary>One line of the setup panel.</summary>
public sealed class SetupStep(string name)
{
    public string Name => name;
    public SetupState State { get; internal set; }
    public string Detail { get; internal set; } = "";

    /// <summary>0 to 1, or null when it cannot be told.</summary>
    public double? Progress { get; internal set; }
}

/// <summary>
/// Gets everything the videos need when the app starts, and starts the servers: ffmpeg, llama.cpp with a model, Python with the voices.
/// Works on Windows, and in the container, whose image (Dockerfile) already has the programs, so that only models and Python packages are missing.
/// The first start downloads, later ones work without internet. What is already installed or running is used as it is.
/// </summary>
public sealed class StudioSetup : BackgroundService
{
    private static readonly TimeSpan RefreshEvery = TimeSpan.FromMilliseconds(500);
    private static readonly bool InContainer = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";

    private readonly StudioOptions _options;
    private readonly ILogger<StudioSetup> _log;
    private readonly ChildProcesses _processes;
    private readonly Downloader _downloader;
    private readonly LocalServer _writer, _voices;
    private readonly (SetupStep Step, Func<SetupStep, CancellationToken, Task> Run)[] _steps;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SemaphoreSlim _retry = new(0, 1);
    private readonly Lazy<Computer> _computer = new(Computer.Inspect);
    private DateTime _refreshed;

    public StudioSetup(IOptions<StudioOptions> options, HttpClient http, ILogger<StudioSetup> log)
    {
        (_options, _log) = (options.Value, log);
        _processes = new ChildProcesses(InFolder("logs"));
        _downloader = new Downloader(http);
        _writer = new LocalServer("llama-server", _options.LlmUrl, "/v1/models", http, _processes);
        _voices = new LocalServer("voices", _options.VoiceUrl, "/", http, _processes);
        _steps = [(new("ffmpeg"), GetFfmpegAsync), (new("Voices"), StartVoicesAsync), (new("Language model"), StartWriterAsync)];
    }

    public IEnumerable<SetupStep> Steps => _steps.Select(s => s.Step);
    public bool IsReady => _ready.Task.IsCompleted;
    public event Action? Changed;

    /// <summary>Waits until everything is there. A server that has crashed since is started again.</summary>
    public async Task ReadyAsync(CancellationToken ct)
    {
        await _ready.Task.WaitAsync(ct);
        await _writer.KeepAliveAsync(ct);
        await _voices.KeepAliveAsync(ct);
    }

    /// <summary>Waits until the language model has left the graphics card, so that the voices fit on it. It comes back by itself when it is asked something.</summary>
    public async Task FreeCardAsync(CancellationToken ct)
    {
        if (!_writer.IsOurs) return;
        for (var end = DateTime.UtcNow.AddMinutes(5); DateTime.UtcNow < end; await Task.Delay(1000, ct))
            if (await _writer.GetAsync("/props", ct) is not { } state || (bool?)JsonNode.Parse(state)?["is_sleeping"] == true) return;
        _log.LogWarning("The language model is still busy, so the voices may be slow");
    }

    public void Retry()
    {
        if (_retry.CurrentCount == 0) _retry.Release();
    }

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        if (InContainer) ChildProcesses.KillLeftovers("llama-server", "python");
        if (_options.AutoSetup && (OperatingSystem.IsWindows() || InContainer))
            while (true)
            {
                foreach (var (step, run) in _steps.Where(s => s.Step.State != SetupState.Done)) await TryAsync(step, run, stopping);
                if (_steps.All(s => s.Step.State == SetupState.Done)) break;
                await _retry.WaitAsync(stopping);
            }
        _ready.SetResult();
        Changed?.Invoke();
    }

    private async Task TryAsync(SetupStep step, Func<SetupStep, CancellationToken, Task> run, CancellationToken ct)
    {
        try
        {
            Show(step, SetupState.Working, "");
            await run(step, ct);
            Show(step, SetupState.Done, "");
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            _log.LogError(e, "Setting up {Step} failed", step.Name);
            Show(step, SetupState.Failed, e.Message);
        }
    }

    private async Task GetFfmpegAsync(SetupStep step, CancellationToken ct)
    {
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        if (!OperatingSystem.IsWindows() || _options.FfmpegPath != "ffmpeg" || path.Split(Path.PathSeparator).Any(folder => File.Exists(Path.Combine(folder, "ffmpeg.exe")))) return;
        await _downloader.GetUnzippedAsync([Downloads.Ffmpeg], InFolder("ffmpeg"), Downloading(step, "ffmpeg"), ct);
        // For this app and all it starts: the chat's media tools and the voices use ffmpeg too.
        Environment.SetEnvironmentVariable("PATH", InFolder("ffmpeg", Path.GetFileNameWithoutExtension(Downloads.Ffmpeg), "bin") + Path.PathSeparator + path);
    }

    private async Task StartWriterAsync(SetupStep step, CancellationToken ct)
    {
        if (!_writer.Url.IsLoopback || await _writer.AnswersAsync(ct)) return;
        if (OperatingSystem.IsWindows())
            await _downloader.GetUnzippedAsync(_computer.Value.Card > 0 ? Downloads.LlamaCuda : Downloads.LlamaVulkan, InFolder("llama"), Downloading(step, "llama.cpp"), ct);

        var (name, model, extra) = ("your model", _options.LlmFile, Array.Empty<string>());
        if (model == "")
        {
            var choice = Downloads.WriterFor(_computer.Value);
            (name, model, extra) = (choice.Name, InFolder("models", choice.FileName), choice.Arguments);
            await _downloader.GetAsync(choice.Url, model, Downloading(step, name), ct);
        }
        Show(step, SetupState.Working, $"Starting {name}");
        // One conversation at a time, and off the card after half a minute without work.
        await _writer.StartAsync(Program("llama", "llama-server"),
            ["-m", model, "--host", "127.0.0.1", "--port", $"{_writer.Url.Port}", "-c", "32768", "-np", "1", "--sleep-idle-seconds", "30", .. extra], null, ct);
    }

    private async Task StartVoicesAsync(SetupStep step, CancellationToken ct)
    {
        if (!_voices.Url.IsLoopback || await _voices.AnswersAsync(ct)) return;
        var engine = Downloads.VoiceEngineFor(_computer.Value);
        var (source, data, python) = (Path.Combine(AppContext.BaseDirectory, "voice"), InFolder("voice"), InFolder("python"));
        var (requirements, server) = (Path.Combine(source, $"requirements-{engine}.txt"), Path.Combine(source, "server.py"));
        var environment = new Dictionary<string, string>
        {
            ["UV_PYTHON_INSTALL_DIR"] = InFolder("uv", "python"), ["UV_CACHE_DIR"] = InFolder("uv", "cache"), ["UV_HTTP_TIMEOUT"] = "300",
            ["PYTHONUTF8"] = "1", ["PYTHONUNBUFFERED"] = "1",
        };
        string[] arguments = [server, "--engine", engine, "--data", data, "--port", $"{_voices.Url.Port}"];
        var interpreter = OperatingSystem.IsWindows() ? Path.Combine(python, "Scripts", "python.exe") : Path.Combine(python, "bin", "python");

        var version = engine + "\n" + await File.ReadAllTextAsync(requirements, ct);
        if (!Installed.Is(python, version))
        {
            if (OperatingSystem.IsWindows()) await _downloader.GetUnzippedAsync([Downloads.Uv], InFolder("uv"), Downloading(step, "uv"), ct);
            await RunAsync("Installing Python", Program("uv", "uv"), ["venv", "--clear", "--managed-python", "--python", "3.12", python]);
            await RunAsync("Installing the voice packages", Program("uv", "uv"), ["pip", "install", "--python", interpreter, "-r", requirements]);
            if (engine == "kokoro")
            {
                await _downloader.GetAsync(Downloads.KokoroModel, Path.Combine(data, "kokoro.onnx"), Downloading(step, "Kokoro"), ct);
                await _downloader.GetAsync(Downloads.KokoroVoices, Path.Combine(data, "voices.bin"), Downloading(step, "Kokoro"), ct);
            }
            await RunAsync("Getting the voice model", interpreter, [.. arguments, "--prepare"]);
            Installed.Mark(python, version);
        }
        Show(step, SetupState.Working, "Starting the voices");
        await _voices.StartAsync(interpreter, arguments, environment, ct);

        Task RunAsync(string what, string program, string[] options)
        {
            Show(step, SetupState.Working, what);
            return _processes.RunAsync(program, options, "voices-setup", environment, line => ShowOften(step, $"{what}: {line}", null), ct);
        }
    }

    private Action<long, long> Downloading(SetupStep step, string what) =>
        (have, total) => ShowOften(step, $"Downloading {what}: {(total < 1e9 ? $"{have / 1e6:0} of {total / 1e6:0} MB" : $"{have / 1e9:0.0} of {total / 1e9:0.0} GB")}", (double)have / total);

    private void ShowOften(SetupStep step, string detail, double? progress)
    {
        if (DateTime.UtcNow - _refreshed < RefreshEvery) return;
        _refreshed = DateTime.UtcNow;
        Show(step, SetupState.Working, detail, progress);
    }

    private void Show(SetupStep step, SetupState state, string detail, double? progress = null)
    {
        (step.State, step.Detail, step.Progress) = (state, detail, progress);
        Changed?.Invoke();
    }

    /// <summary>A downloaded program on Windows. The container has it on the PATH.</summary>
    private string Program(string folder, string name) => OperatingSystem.IsWindows() ? InFolder(folder, $"{name}.exe") : name;

    private string InFolder(params string[] names)
    {
        var root = _options.SetupFolder != "" ? _options.SetupFolder : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GUA");
        return Path.Combine([root, .. names]);
    }

    public override void Dispose()
    {
        _processes.Dispose();
        base.Dispose();
    }
}
