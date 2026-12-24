namespace StoryStudio.Rendering;

public static class BrowserLocator
{
    /// <summary>Finds an installed Chrome, Edge or Chromium.</summary>
    public static string Find(string configured)
    {
        if (configured != "") return File.Exists(configured) ? configured : throw new FileNotFoundException($"StoryStudio:BrowserPath does not exist: {configured}");
        return Candidates().FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("No Chrome or Edge was found. Set StoryStudio:BrowserPath to one.");
    }

    private static IEnumerable<string> Candidates()
    {
        if (OperatingSystem.IsWindows())
        {
            Environment.SpecialFolder[] roots = [Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData];
            string[] browsers = [@"Google\Chrome\Application\chrome.exe", @"Microsoft\Edge\Application\msedge.exe"];
            return from browser in browsers from root in roots select Path.Combine(Environment.GetFolderPath(root), browser);
        }
        if (OperatingSystem.IsMacOS()) return ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge"];
        return ["/usr/bin/google-chrome", "/usr/bin/chromium", "/usr/bin/chromium-browser", "/usr/bin/microsoft-edge"];
    }
}
