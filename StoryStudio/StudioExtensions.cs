using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoryStudio.Audio;
using StoryStudio.Publishing;
using StoryStudio.Rendering;
using StoryStudio.Saga;
using StoryStudio.Setup;
using StoryStudio.Writing;

namespace StoryStudio;

public static class StudioExtensions
{
    public static IServiceCollection AddStoryStudio(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StudioOptions>(configuration.GetSection("StoryStudio"));
        services.AddHttpClient();
        services.AddSingleton(p => ActivatorUtilities.CreateInstance<StudioSetup>(p, Client(p, Timeout.InfiniteTimeSpan)));
        // A big model that does not fit on the card can take an hour for one answer, so these clients wait long.
        services.AddSingleton(p => ActivatorUtilities.CreateInstance<LlmClient>(p, Client(p, TimeSpan.FromHours(3))));
        services.AddSingleton(p => ActivatorUtilities.CreateInstance<VoiceClient>(p, Client(p, TimeSpan.FromHours(1))));
        services.AddSingleton(p => ActivatorUtilities.CreateInstance<InstagramPublisher>(p, Client(p, TimeSpan.FromMinutes(10))));
        services.AddSingleton<Ffmpeg>().AddSingleton<StudioAssets>().AddSingleton<SoundMixer>().AddSingleton<VideoRenderer>();
        services.AddSingleton<StoryWriter>().AddSingleton<SeriesMemory>().AddSingleton<Chronicler>().AddSingleton<StoryStore>().AddSingleton<StoryPipeline>().AddSingleton<StoryQueue>();
        services.AddHostedService(p => p.GetRequiredService<StudioSetup>()).AddHostedService(p => p.GetRequiredService<StoryQueue>());
        return services;
    }

    /// <summary>Serves the finished videos to the page.</summary>
    public static IEndpointRouteBuilder MapStoryStudio(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/story-videos/{id}", (string id, bool? download, StoryStore store) =>
            store.Find(id) is { } story && File.Exists(store.Video(story))
                ? Results.File(store.Video(story), "video/mp4", download == true ? $"{id}.mp4" : null, enableRangeProcessing: true)
                : Results.NotFound());
        return routes;
    }

    private static HttpClient Client(IServiceProvider services, TimeSpan timeout)
    {
        var client = services.GetRequiredService<IHttpClientFactory>().CreateClient();
        client.Timeout = timeout;
        return client;
    }
}
