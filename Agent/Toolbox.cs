using GUA_Blazor.Tools;
using GUA_Blazor.Tools.Filesystem;
using GUA_Blazor.Tools.Terminal;
using GUA_Blazor.Tools.TTS;
using GUA_Blazor.Tools.Web;
using GUA_Blazor.Tools.WhisperTools;
using LlmTornado.Common;

namespace GUA_Blazor.Agent;

/// <summary>The tools of one chat, by the name the model calls them.</summary>
public sealed class Toolbox : IDisposable
{
    public const string Stop = "stop_loop", Ask = "ask_user";

    private static readonly HashSet<string> SlimTools =
    [
        "browser_use", "vision_detect", Stop, Ask, "create_file", "read_file", "edit_file", "list_directory",
        "run_command", "read_terminal_output", "extract_audio", "web_search", "scrape_url",
    ];

    private readonly TerminalSessionStore _terminals = new();
    private readonly Dictionary<string, IAITool> _tools;

    public Toolbox(string sessionId, bool slim)
    {
        IAITool[] tools =
        [
            new CreateFile(sessionId), new ReadFile(sessionId), new EditFile(sessionId), new DeleteFile(sessionId), new MoveFile(sessionId),
            new SearchInFiles(sessionId), new ListDirectory(sessionId), new ZipDirectory(sessionId), new UnzipFile(sessionId), new CreatePdf(sessionId),
            new RunCommand(_terminals, sessionId), new ReadTerminalOutput(_terminals),
            new ExtractAudio(sessionId), new TranscribeAudio(sessionId), new BurnSubtitles(sessionId),
            new TextToSpeech(sessionId), new SendVoiceMessage(sessionId), new MergeAudio(sessionId), new MergeAudioWithVideo(sessionId),
            new WebSearch(), new ScrapeUrl(), new GitIngestTool(), new BrowserUseTool(), new VisionDetectTool(),
            new StopTool(), new AskUser(),
        ];
        _tools = tools.Select(t => (Tool: t, t.GetToolFunction().Name)).Where(t => !slim || SlimTools.Contains(t.Name)).ToDictionary(t => t.Name, t => t.Tool);
    }

    public IAITool? Find(string name) => _tools.GetValueOrDefault(name);

    /// <summary>The descriptions sent to the model.</summary>
    public List<Tool> Describe() => [.. _tools.Values.Select(t => new Tool(t.GetToolFunction()))];

    /// <summary>Ends the commands that are still running, so none are left behind.</summary>
    public void Dispose() => _terminals.KillAll();
}
