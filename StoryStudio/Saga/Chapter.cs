namespace StoryStudio.Saga;

/// <summary>
/// What the series knows after one episode. Kept as chapter.json next to the episode, so a rejected video takes its events with it.
/// </summary>
public sealed class Chapter
{
    public int Number { get; set; }
    public string Title { get; set; } = "";

    /// <summary>What happened in this episode.</summary>
    public string Summary { get; set; } = "";

    /// <summary>Everything that is true by now, older episodes included.</summary>
    public List<string> Facts { get; set; } = [];

    /// <summary>Everything the viewers still want to know, older episodes included.</summary>
    public List<string> OpenQuestions { get; set; } = [];

    /// <summary>Bodies that ended the episode changed, such as "mom: neck 2.5".</summary>
    public List<string> Bodies { get; set; } = [];
}
