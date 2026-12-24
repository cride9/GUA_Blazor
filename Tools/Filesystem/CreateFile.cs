using LlmTornado.Common;
using System.Text;
using System.Text.Json.Serialization;

namespace GUA_Blazor.Tools.Filesystem;

public class CreateFile : AITool<CreateFileArguments>
{
    public CreateFile(string sessionId) : base(sessionId) { }

    protected override string Execute(CreateFileArguments args)
    {
        // The model may put the file name in either argument.
        var filePath = Sandbox.Resolve(Path.IsPathRooted(args.Path) && Path.HasExtension(args.Path) ? args.Path : Path.Combine(args.Path ?? "", args.Filename ?? ""), SessionId);

        if (File.Exists(filePath))
        {
            var baseName = Path.GetFileNameWithoutExtension(filePath);
            var ext = Path.GetExtension(filePath);
            var dir = Path.GetDirectoryName(filePath)!;
            filePath = Path.Combine(dir, $"{baseName}_{DateTime.Now:yyyyMMdd_HHmmss}{ext}");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, args.Content, new UTF8Encoding(false));
        var downloadUrl = SessionFolders.Url(SessionId, filePath);
        return $"File created: {filePath}. Download link: [Download file]({downloadUrl})";
    }

    public override ToolFunction GetToolFunction() => new ToolFunction(
        "create_file", "Creates a new text based file.", new
        {
            type = "object",
            properties = new
            {
                path = new { type = "string" },
                filename = new { type = "string" },
                content = new { type = "string" }
            },
            required = new List<string> { "path", "filename", "content" }
        });
}

public class CreateFileArguments
{
    [JsonPropertyName("path")]
    public string? Path { get; set; }

    [JsonPropertyName("filename")]
    public string? Filename { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }
}
