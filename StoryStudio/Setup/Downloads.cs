namespace StoryStudio.Setup;

/// <param name="Arguments">Extra arguments for llama-server.</param>
public sealed record WriterModel(string Name, string Url, string[] Arguments)
{
    public string FileName => Url[(Url.LastIndexOf('/') + 1)..];
}

/// <summary>Everything the setup gets from the internet. The programs are for Windows, the container has them from its Dockerfile. Versions are fixed, so that what works today still works next year.</summary>
internal static class Downloads
{
    public const string LlamaVersion = "b13710";
    private const string LlamaRelease = $"https://github.com/ggml-org/llama.cpp/releases/download/{LlamaVersion}";
    public static readonly string[] LlamaCuda = [$"{LlamaRelease}/llama-{LlamaVersion}-bin-win-cuda-12.4-x64.zip", $"{LlamaRelease}/cudart-llama-bin-win-cuda-12.4-x64.zip"];
    public static readonly string[] LlamaVulkan = [$"{LlamaRelease}/llama-{LlamaVersion}-bin-win-vulkan-x64.zip"]; // other cards, and no card

    public const string Uv = "https://github.com/astral-sh/uv/releases/download/0.14.0/uv-x86_64-pc-windows-msvc.zip";
    public const string Ffmpeg = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";

    private const string KokoroRelease = "https://github.com/thewh1teagle/kokoro-onnx/releases/download/model-files-v1.0";
    public const string KokoroModel = $"{KokoroRelease}/kokoro-v1.0.onnx";
    public const string KokoroVoices = $"{KokoroRelease}/voices-v1.0.bin";

    /// <summary>The best story writer among the open models, 17 GB. What does not fit on the card runs from memory, which works but is slow.</summary>
    private static readonly WriterModel Muse = new("Muse Glimmer 30B",
        "https://huggingface.co/meta-models/Muse-Glimmer-30B-GGUF/resolve/main/Muse-Glimmer-30B-KQuant-17GB-Q4_K_M.gguf", ["--reasoning-effort", "low"]);

    /// <summary>7 GB, for computers that cannot hold the big one.</summary>
    private static readonly WriterModel Gemma = new("Gemma 4 12B",
        "https://huggingface.co/unsloth/gemma-4-12b-it-GGUF/resolve/main/gemma-4-12b-it-Q4_K_M.gguf", []);

    public static WriterModel WriterFor(Computer computer) => computer.Card + computer.Memory >= 30 ? Muse : Gemma;

    /// <summary>VoxCPM2 takes 6 to 8 GB of video memory. Smaller cards get Kokoro, which runs on the processor.</summary>
    public static string VoiceEngineFor(Computer computer) => computer.Card >= 7.5 ? "voxcpm" : "kokoro";
}
