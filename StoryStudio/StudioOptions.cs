using StoryStudio.Models;

namespace StoryStudio;

/// <summary>Settings from the "StoryStudio" section of appsettings.json.</summary>
public sealed class StudioOptions
{
    public string LlmUrl { get; set; } = "http://localhost:8080";
    public string LlmModel { get; set; } = "local";
    public string LlmApiKey { get; set; } = "";
    public string VoiceUrl { get; set; } = "http://localhost:8083";
    public string FfmpegPath { get; set; } = "ffmpeg";

    /// <summary>Chrome or Edge. Empty: the usual install locations are searched.</summary>
    public string BrowserPath { get; set; } = "";
    public string BrowserArgs { get; set; } = "";
    public string DataFolder { get; set; } = "stories";

    /// <summary>The face and voice of the channel: the same hero tells every story.</summary>
    public CastMember Hero { get; set; } = new()
    {
        Id = Vocabulary.Hero, Name = "Milo",
        Voice = "A playful teenage boy, bright and a little breathy, talks fast like he is telling a friend a secret, American accent",
        Look = new Look { Age = "kid", Skin = "tan", Hair = "curly", HairColor = "brown", Shirt = "yellow", Pants = "blue" },
    };

    public double MinSeconds { get; set; } = 61;

    /// <summary>How many new videos to make a day without being asked. 0 turns this off.</summary>
    public int VideosPerDay { get; set; }

    /// <summary>Post to Instagram without waiting for approval.</summary>
    public bool AutoPublish { get; set; }

    public InstagramOptions Instagram { get; set; } = new();
}

public sealed class InstagramOptions
{
    public string Host { get; set; } = "https://graph.instagram.com/v24.0";
    public string AccountId { get; set; } = "";
    public string AccessToken { get; set; } = "";
    public bool IsConfigured => AccountId != "" && AccessToken != "";
}
