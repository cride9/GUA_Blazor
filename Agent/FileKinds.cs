namespace GUA_Blazor.Agent;

public enum FileKind { Other, Image, Text, Pdf, Video, Audio }

public static class FileKinds
{
    private static readonly Dictionary<string, FileKind> Kinds = new[]
    {
        (FileKind.Image, ".jpg .jpeg .png .gif .webp"),
        (FileKind.Text, ".txt .md .csv .json .xml .yaml .yml .html .htm .css .js .ts .cs .py .java .cpp .c .h .sql .log .ini .config"),
        (FileKind.Pdf, ".pdf"),
        (FileKind.Video, ".mp4 .mkv .avi .mov .webm"),
        (FileKind.Audio, ".mp3 .wav .ogg .flac .m4a"),
    }.SelectMany(k => k.Item2.Split(' ').Select(e => (Extension: e, Kind: k.Item1))).ToDictionary(k => k.Extension, k => k.Kind, StringComparer.OrdinalIgnoreCase);

    public static FileKind Of(string file) => Kinds.GetValueOrDefault(Path.GetExtension(file));

    public static string MimeType(string image) => Path.GetExtension(image).ToLowerInvariant() switch { ".png" => "image/png", ".gif" => "image/gif", ".webp" => "image/webp", _ => "image/jpeg" };

    public static string Icon(string file) => Of(file) switch
    {
        FileKind.Image => "🖼️", FileKind.Text => "📝", FileKind.Pdf => "📄", FileKind.Video => "🎬", FileKind.Audio => "🎵", _ => "📎",
    };
}
