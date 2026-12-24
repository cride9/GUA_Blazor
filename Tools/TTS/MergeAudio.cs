using LlmTornado.Common;
using System.Text.Json.Serialization;

namespace GUA_Blazor.Tools.TTS;

public class MergeAudio : AITool<MergeAudioArguments>
{
    public MergeAudio(string sessionId) : base(sessionId) { }

    protected override async Task<object?> ExecuteAsync(MergeAudioArguments args)
    {
        if (args.AudioFiles is not { Count: > 0 }) throw new ArgumentException("audio_files is empty.");
        var output = Sandbox.Resolve(args.OutputFilename ?? "merged_audio.wav", SessionId);
        var list = Path.Combine(WorkPath, $"concat_{Guid.NewGuid():N}.txt");
        try
        {
            // ffmpeg's own list format: a quote inside a quoted name is written as '\''
            await File.WriteAllLinesAsync(list, args.AudioFiles.Select(f => $"file '{Sandbox.Resolve(f, SessionId).Replace('\\', '/').Replace("'", @"'\''")}'"));
            await FfmpegRunner.RunAsync(TimeSpan.FromMinutes(2), "-f", "concat", "-safe", "0", "-i", list, "-c", "copy", output);
        }
        finally { File.Delete(list); }
        return $"Merged audio saved: {output}";
    }

    public override ToolFunction GetToolFunction() => new ToolFunction(
        "merge_audio",
        "Merges multiple .wav audio files sequentially into one using FFmpeg.",
        new
        {
            type = "object",
            properties = new
            {
                audio_files = new
                {
                    type = "array",
                    items = new { type = "string" },
                    description = "Ordered list of absolute paths to .wav files to merge"
                },
                output_filename = new { type = "string", description = "Output filename e.g. 'story.wav'" }
            },
            required = new List<string> { "audio_files" }
        });
}

public class MergeAudioArguments
{
    [JsonPropertyName("audio_files")]
    public List<string>? AudioFiles { get; set; }

    [JsonPropertyName("output_filename")]
    public string? OutputFilename { get; set; }
}
