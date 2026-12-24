using System.Text.Json;
using GUA_Blazor.Agent;
using GUA_Blazor.Chat;
using GUA_Blazor.Components;
using GUA_Blazor.Tools;
using GUA_Blazor.Tools.Web;
using Microsoft.Extensions.FileProviders;
using StoryStudio;

var builder = WebApplication.CreateBuilder(args);
SessionFolders.Root = Path.Combine(builder.Environment.ContentRootPath, "sessions");
Directory.CreateDirectory(SessionFolders.Root);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton(AgentSettings.FromEnvironment());
builder.Services.AddSingleton<ChatStore>().AddSingleton<ChatService>();
builder.Services.AddStoryStudio(builder.Configuration);

var app = builder.Build();

try { await BrowserSession.Instance.EnsureInitializedAsync(); }
catch (Exception e) { app.Logger.LogWarning("Playwright could not start, so the browser tools will not work: {Reason}", e.Message); }

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(SessionFolders.Root), RequestPath = "/sessions" });
app.UseAntiforgery();

app.MapStaticAssets();
app.MapStoryStudio();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode().AddAdditionalAssemblies(typeof(StudioOptions).Assembly);
app.MapPost("/api/agent", AgentEndpoint.RunAsync);

app.Run();
