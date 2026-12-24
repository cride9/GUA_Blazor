using System.Security;

namespace GUA_Blazor.Tools;

/// <summary>Keeps every file tool inside the folder of its own chat.</summary>
internal static class Sandbox
{
    /// <summary>Turns a path from the model into a full path. Empty means the work folder itself.</summary>
    internal static string Resolve(string? path, string sessionId)
    {
        var work = SessionFolders.Work(sessionId);
        path = path?.Trim() ?? "";
        if (Path.IsPathFullyQualified(path) && SessionFolders.IsInside(path, SessionFolders.Of(sessionId))) return Path.GetFullPath(path);

        // Models often write "/file.txt" when they mean the work folder.
        var full = Path.GetFullPath(Path.Combine(work, path.TrimStart('/', '\\')));
        return SessionFolders.IsInside(full, SessionFolders.Of(sessionId)) ? full : throw new SecurityException("Access denied: the path is outside this chat's folder.");
    }
}
