using System.Diagnostics;

namespace StoryStudio.Setup;

/// <summary>Starts programs that end together with this app, even when the debugger kills it. What they print goes to a log file.</summary>
public sealed class ChildProcesses(string logs) : IDisposable
{
    private readonly KillOnCloseJob? _job = OperatingSystem.IsWindows() ? new KillOnCloseJob() : null;
    private readonly List<Process> _running = [];

    /// <param name="onLine">Gets every line it prints.</param>
    public Process Start(string program, IEnumerable<string> arguments, string logName, IReadOnlyDictionary<string, string>? environment = null, Action<string>? onLine = null)
    {
        var info = new ProcessStartInfo(program, arguments)
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(program),
        };
        foreach (var (name, value) in environment ?? new Dictionary<string, string>()) info.Environment[name] = value;

        Directory.CreateDirectory(logs);
        var log = TextWriter.Synchronized(new StreamWriter(new FileStream(LogFile(logName), FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true });
        var process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, e) => Print(e.Data);
        process.ErrorDataReceived += (_, e) => Print(e.Data);
        process.Start();
        if (OperatingSystem.IsWindows()) _job?.Add(process);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        lock (_running) _running.Add(process);
        return process;

        void Print(string? line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            log.WriteLine(line);
            onLine?.Invoke(line.Trim());
        }
    }

    /// <summary>Runs a program to its end, and fails if it does.</summary>
    public async Task RunAsync(string program, IEnumerable<string> arguments, string logName, IReadOnlyDictionary<string, string> environment, Action<string> onLine, CancellationToken ct)
    {
        using var process = Start(program, arguments, logName, environment, onLine);
        try { await process.WaitForExitAsync(ct); }
        finally { Forget(process); }
        if (process.ExitCode != 0) throw new InvalidOperationException(LastWords(logName));
    }

    /// <summary>The end of a program's log, for an error message.</summary>
    public string LastWords(string logName)
    {
        using var reader = new StreamReader(new FileStream(LogFile(logName), FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        var lines = reader.ReadToEnd().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return $"{string.Join('\n', lines.TakeLast(6))}\n(All of it: {LogFile(logName)})";
    }

    /// <summary>For the container, where a killed app leaves its programs running until the container stops.</summary>
    public static void KillLeftovers(params string[] names)
    {
        foreach (var process in names.SelectMany(Process.GetProcessesByName)) Kill(process);
    }

    public void Dispose()
    {
        lock (_running) foreach (var process in _running) Kill(process);
        if (OperatingSystem.IsWindows()) _job?.Dispose();
    }

    private void Forget(Process process)
    {
        Kill(process);
        lock (_running) _running.Remove(process);
    }

    private static void Kill(Process process)
    {
        if (!process.HasExited) process.Kill(entireProcessTree: true);
    }

    private string LogFile(string name) => Path.Combine(logs, $"{name}.log");
}
