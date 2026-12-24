namespace StoryStudio.Models;

/// <summary>One story: who is in it, what is said, and what is seen. The renderer gets exactly this.</summary>
public sealed class Episode
{
    public string Title { get; set; } = "";
    public string Caption { get; set; } = "";
    public List<string> Hashtags { get; set; } = [];
    public string Music { get; set; } = "sneaky";
    public List<CastMember> Cast { get; set; } = [];
    public List<Shot> Shots { get; set; } = [];

    public string FullCaption => $"{Caption}\n\n{string.Join(' ', Hashtags.Select(h => "#" + h.TrimStart('#')))}".Trim();
}

public sealed class CastMember
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Voice { get; set; } = "";
    public Look Look { get; set; } = new();
}

public sealed class Look
{
    public string Age { get; set; } = "adult";
    public string Skin { get; set; } = "tan";
    public string Hair { get; set; } = "short";
    public string HairColor { get; set; } = "brown";
    public string Shirt { get; set; } = "red";
    public string Pants { get; set; } = "navy";
    public string Accessory { get; set; } = "none";
}

/// <summary>One cut: a spoken line and the picture under it.</summary>
public sealed class Shot
{
    public string Speaker { get; set; } = Vocabulary.Hero;
    public string Text { get; set; } = "";
    public string Emotion { get; set; } = "";
    public string Set { get; set; } = "street";
    public string Time { get; set; } = "day";
    public string Camera { get; set; } = "medium";
    public string Move { get; set; } = "push";
    public string? Focus { get; set; }
    public string Fx { get; set; } = "none";
    public string Prop { get; set; } = "none";
    /// <summary>The face of a crowd of townspeople staring at the middle.</summary>
    public string Crowd { get; set; } = "none";
    public string? PopText { get; set; }

    /// <summary>Seconds into the shot when the effect and the size change happen.</summary>
    public double? HitAt { get; set; }

    /// <summary>The size change takes the whole shot instead of popping.</summary>
    public bool Slow { get; set; }
    public bool CutMusic { get; set; }

    /// <summary>Length of a shot nobody speaks in.</summary>
    public double? Seconds { get; set; }
    public List<Actor> Actors { get; set; } = [];
}

/// <summary>Stretch, neck, head, scale and opacity stay as they are until a later shot changes them.</summary>
public sealed class Actor
{
    public string Id { get; set; } = "";
    public string At { get; set; } = "center";
    public string Pose { get; set; } = "stand";
    public string Face { get; set; } = "neutral";
    public string Look { get; set; } = "camera";
    public string Turn { get; set; } = "auto";
    /// <summary>Metres added to the body.</summary>
    public double? Stretch { get; set; }

    /// <summary>Length of the neck in metres.</summary>
    public double? Neck { get; set; }

    /// <summary>Head size, 1 is normal.</summary>
    public double? Head { get; set; }
    public double? Scale { get; set; }
    public double? Opacity { get; set; }
}
