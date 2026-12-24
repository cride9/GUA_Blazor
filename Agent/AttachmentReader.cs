using LlmTornado.Chat;
using LlmTornado.Images;
using UglyToad.PdfPig;

namespace GUA_Blazor.Agent;

/// <summary>Turns uploaded files into something the model can read.</summary>
public static class AttachmentReader
{
    public static ChatMessagePart[] Read(string message, IEnumerable<string> files) => [new ChatMessagePart(message), .. files.Select(Read)];

    private static ChatMessagePart Read(string file)
    {
        var name = Path.GetFileName(file);
        return FileKinds.Of(file) switch
        {
            FileKind.Image => new ChatMessagePart($"data:{FileKinds.MimeType(file)};base64,{Convert.ToBase64String(File.ReadAllBytes(file))}", ImageDetail.High),
            FileKind.Text => new ChatMessagePart($"[Attached file: {name}]\n```\n{File.ReadAllText(file)}\n```"),
            FileKind.Pdf => new ChatMessagePart($"[Attached PDF: {name}]\n{PdfText(file)}"),
            FileKind.Video => new ChatMessagePart($"[Attached video file: {name}]\nFull path: {file}\nUse extract_audio and then transcribe_audio to transcribe it, and burn_subtitles to add subtitles."),
            FileKind.Audio => new ChatMessagePart($"[Attached audio file: {name}]\nFull path: {file}\nUse transcribe_audio to transcribe it."),
            _ => new ChatMessagePart($"[Attached file: {name}, a binary format whose content is not available]\nFull path: {file}"),
        };
    }

    private static string PdfText(string file)
    {
        using var document = PdfDocument.Open(file);
        return string.Join("\n", document.GetPages().Select(p => p.Text));
    }
}
