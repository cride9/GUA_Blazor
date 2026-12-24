using LlmTornado.Common;
using System.Text.Json.Serialization;

namespace GUA_Blazor.Tools.TTS;

public class MergeAudioWithVideo : AITool<MergeAudioWithVideoArguments>
{
    public MergeAudioWithVideo(string sessionId) : base(sessionId) { }

    protected override async Task<object?> ExecuteAsync(MergeAudioWithVideoArguments args)
    {
        var output = Sandbox.Resolve(args.OutputFilename ?? "final_video.mp4", SessionId);
        await FfmpegRunner.RunAsync(TimeSpan.FromMinutes(5),
            "-stream_loop", "-1", "-i", Sandbox.Resolve(args.VideoPath, SessionId), "-i", Sandbox.Resolve(args.AudioPath, SessionId),
            "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-shortest", output);
        return $"Final video saved: {output}";
    }

    public override ToolFunction GetToolFunction() => new ToolFunction(
        "merge_audio_with_video",
        "Merges a TTS audio file with a video. Loops the video if it is shorter than the audio. Replaces original video audio.",
        new
        {
            type = "object",
            properties = new
            {
                video_path = new { type = "string", description = "Absolute path to the source video (e.g. minecraft parkour)." },
                audio_path = new { type = "string", description = "Absolute path to the merged TTS audio .wav file." },
                output_filename = new { type = "string", description = "Output filename e.g. 'final_video.mp4'" }
            },
            required = new List<string> { "video_path", "audio_path" }
        });
}

public class MergeAudioWithVideoArguments
{
    [JsonPropertyName("video_path")]
    public string? VideoPath { get; set; }

    [JsonPropertyName("audio_path")]
    public string? AudioPath { get; set; }

    [JsonPropertyName("output_filename")]
    public string? OutputFilename { get; set; }
}
