namespace GUA_Blazor.Tools;

/// <summary>Where the files of each chat are kept.</summary>
public static class SessionFolders
{
    /// <summary>Set once at start.</summary>
    public static string Root { get; set; } = Path.GetFullPath("sessions");

    public static string Of(string sessionId)
    {
        var path = Path.GetFullPath(Path.Combine(Root, sessionId));
        if (sessionId.Length == 0 || !IsInside(path, Root)) throw new UnauthorizedAccessException("Invalid session id.");
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>The folder the agent works in, and where uploads go.</summary>
    public static string Work(string sessionId) => Directory.CreateDirectory(Path.Combine(Of(sessionId), "work")).FullName;

    public static string Screenshots(string sessionId) => Directory.CreateDirectory(Path.Combine(Of(sessionId), "screenshots")).FullName;

    /// <summary>The address a file inside a session is served at.</summary>
    public static string Url(string sessionId, string file)
    {
        var relative = Path.GetRelativePath(Of(sessionId), file).Replace('\\', '/');
        return $"/sessions/{sessionId}/{string.Join('/', relative.Split('/').Select(Uri.EscapeDataString))}";
    }

    /// <summary>Compares whole folder names, so "sessions/abc" does not contain "sessions/abcd".</summary>
    public static bool IsInside(string path, string folder)
    {
        var relative = Path.GetRelativePath(folder, path);
        return relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar) && !Path.IsPathRooted(relative);
    }
}
