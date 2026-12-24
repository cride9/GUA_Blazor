namespace StoryStudio.Models;

public enum StoryState { Waiting, Writing, Recording, Rendering, Ready, Publishing, Published, Rejected, Failed }

/// <summary>What is known about one video. Kept as story.json in its own folder.</summary>
public sealed class StoryRecord
{
    public string Id { get; init; } = "";
    public DateTimeOffset Created { get; init; } = DateTimeOffset.Now;
    public string Wish { get; init; } = "";

    /// <summary>Part of the series, or a story that stands alone.</summary>
    public bool Continues { get; init; }

    /// <summary>Episode number in the series.</summary>
    public int? Number { get; set; }
    public string Title { get; set; } = "";
    public string Caption { get; set; } = "";
    public double Seconds { get; set; }
    public StoryState State { get; set; }
    public string? Error { get; set; }
    public string? InstagramId { get; set; }

    public bool IsWorking => State is StoryState.Waiting or StoryState.Writing or StoryState.Recording or StoryState.Rendering or StoryState.Publishing;
}
