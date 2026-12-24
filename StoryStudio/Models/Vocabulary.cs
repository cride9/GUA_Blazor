namespace StoryStudio.Models;

/// <summary>Everything the renderer can draw. The model may only choose from these words.</summary>
public static class Vocabulary
{
    /// <summary>The hero of every episode, who also tells the story.</summary>
    public const string Hero = "me";

    public static readonly string[] Sets = ["town", "street", "house", "park", "stage", "hallway", "classroom", "court", "livingroom", "clouds"];
    public static readonly string[] Times = ["day", "sunset", "night"];
    public static readonly string[] Cameras = ["medium", "close", "wide", "low", "high"];
    public static readonly string[] Moves = ["push", "pull", "arcleft", "arcright", "spin", "dive", "rise", "roll", "whip", "vertigo"];
    public static readonly string[] Effects = ["none", "crack", "pop", "whoosh", "boing", "shrink", "crash", "boom", "shake", "sparkle", "wind"];
    public static readonly string[] Props = ["none", "paper", "phone", "ball", "trophy", "gift", "suitcase"];
    public static readonly string[] Spots = ["left", "center", "right", "farleft", "farright", "backleft", "back", "backright"];
    public static readonly string[] Poses = ["stand", "walk", "run", "talk", "point", "cheer", "shrug", "hug", "reach", "cry", "jump", "scared", "lean", "float", "glitch"];
    public static readonly string[] Faces = ["neutral", "happy", "worried", "shocked", "sad", "smug", "angry", "grin", "void", "dizzy"];
    public static readonly string[] Crowds = ["none", "neutral", "happy", "shocked", "void", "grin"];
    public static readonly string[] Looks = ["camera", "left", "right", "up", "down"];
    public static readonly string[] Turns = ["auto", "left", "right", "away"];
    public static readonly string[] Ages = ["kid", "teen", "adult"];
    public static readonly string[] Skins = ["light", "tan", "olive", "deep", "dark"];
    public static readonly string[] Hairs = ["short", "curly", "long", "bun", "spiky", "cap", "bald"];
    public static readonly string[] HairColors = ["black", "brown", "blond", "ginger", "silver", "purple", "teal"];
    public static readonly string[] Clothes = ["red", "orange", "yellow", "green", "teal", "blue", "navy", "purple", "pink", "white", "gray", "black", "brown"];
    public static readonly string[] Accessories = ["none", "glasses", "tophat", "crown", "tie", "backpack", "headband", "scarf"];
    public static readonly string[] Music = ["sneaky", "warm", "tense"];

    /// <summary>Puts right whatever a model still got wrong, so that every episode can be rendered.</summary>
    public static void Repair(Episode episode)
    {
        episode.Music = Pick(episode.Music, Music);
        episode.Cast = [.. episode.Cast.Where(c => c.Id != "").DistinctBy(c => c.Id)];
        var ids = episode.Cast.Select(c => c.Id).ToHashSet();
        foreach (var look in episode.Cast.Select(c => c.Look))
        {
            look.Age = Pick(look.Age, Ages, "adult"); look.Skin = Pick(look.Skin, Skins); look.Hair = Pick(look.Hair, Hairs);
            look.HairColor = Pick(look.HairColor, HairColors); look.Accessory = Pick(look.Accessory, Accessories);
            look.Shirt = Pick(look.Shirt, Clothes); look.Pants = Pick(look.Pants, Clothes, "navy");
        }

        foreach (var shot in episode.Shots)
        {
            if (!ids.Contains(shot.Speaker)) shot.Speaker = Hero;
            shot.Set = Pick(shot.Set, Sets, "street"); shot.Time = Pick(shot.Time, Times); shot.Camera = Pick(shot.Camera, Cameras);
            shot.Move = Pick(shot.Move, Moves); shot.Fx = Pick(shot.Fx, Effects); shot.Prop = Pick(shot.Prop, Props); shot.Crowd = Pick(shot.Crowd, Crowds);
            shot.PopText = shot.PopText?.Trim() is { Length: > 0 and <= 14 } text ? text.ToUpperInvariant() : null;
            shot.Actors = [.. shot.Actors.Where(a => ids.Contains(a.Id)).DistinctBy(a => a.Id).Take(4)];
            if (shot.Actors.Count == 0 && ids.Contains(shot.Speaker)) shot.Actors.Add(new Actor { Id = shot.Speaker });
            if (shot.Focus is null || shot.Actors.All(a => a.Id != shot.Focus)) shot.Focus = null;

            var free = new Queue<string>(Spots.Except(shot.Actors.Select(a => a.At)));
            var taken = new HashSet<string>();
            foreach (var actor in shot.Actors)
            {
                actor.At = Pick(actor.At, Spots, "center"); actor.Pose = Pick(actor.Pose, Poses); actor.Face = Pick(actor.Face, Faces);
                actor.Look = Pick(actor.Look, Looks); actor.Turn = Pick(actor.Turn, Turns);
                if (!taken.Add(actor.At) && free.TryDequeue(out var spot)) actor.At = spot;
                actor.Stretch = Limit(actor.Stretch, -0.6, 20); actor.Neck = Limit(actor.Neck, -0.12, 20);
                actor.Head = Limit(actor.Head, 0.3, 4); actor.Scale = Limit(actor.Scale, 0.15, 4); actor.Opacity = Limit(actor.Opacity, 0, 1);
            }
        }
    }

    private static string Pick(string? value, string[] allowed, string? fallback = null) =>
        value is not null && allowed.Contains(value) ? value : fallback ?? allowed[0];

    private static double? Limit(double? value, double min, double max) => value is { } v ? Math.Clamp(v, min, max) : null;
}
