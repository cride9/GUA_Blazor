using LlmTornado.Common;
using System.Text.Json.Serialization;

namespace GUA_Blazor.Tools.WhisperTools;

public class ExtractAudio : AITool<ExtractAudioArguments>
{
    public ExtractAudio(string sessionId) : base(sessionId) { }

    protected override async Task<object?> ExecuteAsync(ExtractAudioArguments args)
    {
        var video = Sandbox.Resolve(args.VideoPath, SessionId);
        var audio = Path.Combine(WorkPath, Path.GetFileNameWithoutExtension(video) + ".mp3");
        await FfmpegRunner.RunAsync(TimeSpan.FromMinutes(5), "-i", video, "-vn", "-c:a", "libmp3lame", "-b:a", "128k", audio);
        return $"Audio extracted: {audio}";
    }

    public override ToolFunction GetToolFunction() => new ToolFunction(
        "extract_audio",
        "Extracts audio from a video file (mp4, mkv, avi, mov) and saves it as mp3.",
        new
        {
            type = "object",
            properties = new
            {
                video_path = new { type = "string", description = "Absolute path to the video file." }
            },
            required = new List<string> { "video_path" }
        });
}

public class ExtractAudioArguments
{
    [JsonPropertyName("video_path")]
    public string? VideoPath { get; set; }
}
