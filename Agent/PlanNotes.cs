using GUA_Blazor.Tools;

namespace GUA_Blazor.Agent;

/// <summary>Reads the plan the agent keeps in planning/*.md, to remind it between turns.</summary>
public static class PlanNotes
{
    private const int MaxLength = 600;

    public static string Read(string sessionId)
    {
        var folder = Path.Combine(SessionFolders.Work(sessionId), "planning");
        var plan = Lines(folder, "task_plan.md");
        if (plan.Length == 0) return "";

        var goal = plan.SkipWhile(l => !l.StartsWith("## Goal")).Skip(1).FirstOrDefault(l => l != "" && !l.StartsWith('#'));
        string[] notes =
        [
            .. goal is null ? [] : new[] { $"Goal: {goal}" },
            "Plan:", .. plan.Where(l => l.StartsWith("- [")),
            .. Section("Recent progress:", Lines(folder, "progress.md").TakeLast(5)),
            .. Section("Key findings:", Lines(folder, "findings.md").TakeLast(3)),
        ];
        var text = string.Join("\n", notes);
        return text.Length > MaxLength ? text[..MaxLength] + "..." : text;
    }

    private static IEnumerable<string> Section(string title, IEnumerable<string> lines) => lines.Any() ? lines.Prepend(title) : [];

    private static string[] Lines(string folder, string file)
    {
        try { return [.. File.ReadLines(Path.Combine(folder, file)).Select(l => l.Trim())]; }
        catch (IOException) { return []; } // not written yet, or being written right now
    }
}
