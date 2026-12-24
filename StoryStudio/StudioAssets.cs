using Microsoft.AspNetCore.Hosting;

namespace StoryStudio;

/// <summary>Finds the files in this library's wwwroot, both while developing and once published.</summary>
public sealed class StudioAssets(IWebHostEnvironment environment)
{
    public string File(string name) =>
        environment.WebRootFileProvider.GetFileInfo($"_content/StoryStudio/studio/{name}").PhysicalPath
        ?? throw new FileNotFoundException($"The studio file '{name}' is missing.");
}
