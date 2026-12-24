using System.Text.Json.Nodes;
using static StoryStudio.Models.Vocabulary;

namespace StoryStudio.Writing;

/// <summary>The JSON schemas the model has to answer in, built from the words the renderer knows.</summary>
internal static class Schema
{
    public static JsonObject Ideas => Object(("ideas", Array(Object(
        ("rule", Text()), ("catchphrase", Text()), ("whyItHooks", Text()), ("ending", Text()), ("score", Number(1, 10))), 6, 6)));

    public static JsonObject Script => Object(
        ("title", Text()), ("caption", Text()), ("hashtags", Array(Text(), 3, 6)), ("music", OneOf(Music)),
        ("cast", Array(Object(("id", Text()), ("name", Text()), ("voice", Text()), ("look", Object(
            ("age", OneOf(Ages)), ("skin", OneOf(Skins)), ("hair", OneOf(Hairs)), ("hairColor", OneOf(HairColors)),
            ("shirt", OneOf(Clothes)), ("pants", OneOf(Clothes)), ("accessory", OneOf(Accessories))))), 1, 8)),
        ("lines", Array(Object(("speaker", Text()), ("text", Text()), ("emotion", Text())), 24, 40)));

    public static JsonObject Chapter => Object(("summary", Text()), ("facts", Array(Text(), 1, 24)), ("openQuestions", Array(Text(), 1, 6)));

    /// <summary>Exactly one shot for every line, so that no line can get lost.</summary>
    public static JsonObject Shots(int lines, IReadOnlyCollection<string> cast) => Object(("shots", Array(Object(
        ("set", OneOf(Sets)), ("time", OneOf(Times)), ("camera", OneOf(Cameras)), ("move", OneOf(Moves)), ("focus", OneOf(cast)),
        ("fx", OneOf(Effects)), ("prop", OneOf(Props)), ("crowd", OneOf(Crowds)), ("popText", Text()), ("hitAt", Number(0, 3)), ("slow", Boolean()), ("cutMusic", Boolean()),
        ("actors", Array(Actor(cast), 1, 4))), lines, lines)));

    private static JsonObject Actor(IReadOnlyCollection<string> cast)
    {
        var actor = Object(("id", OneOf(cast)), ("at", OneOf(Spots)), ("pose", OneOf(Poses)), ("face", OneOf(Faces)), ("look", OneOf(Looks)), ("turn", OneOf(Turns)));
        // Left out unless they change, so they are not in "required".
        var optional = actor["properties"]!.AsObject();
        optional["neck"] = Number(-0.12, 20); optional["head"] = Number(0.3, 4); optional["stretch"] = Number(-0.6, 20);
        optional["scale"] = Number(0.15, 4); optional["opacity"] = Number(0, 1);
        return actor;
    }

    private static JsonObject Object(params (string Name, JsonObject Type)[] properties) => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject(properties.Select(p => KeyValuePair.Create(p.Name, (JsonNode?)p.Type))),
        ["required"] = new JsonArray([.. properties.Select(p => (JsonNode)p.Name)]),
        ["additionalProperties"] = false,
    };

    private static JsonObject Array(JsonObject items, int min, int max) => new() { ["type"] = "array", ["items"] = items, ["minItems"] = min, ["maxItems"] = max };
    private static JsonObject OneOf(IEnumerable<string> values) => new() { ["type"] = "string", ["enum"] = new JsonArray([.. values.Select(v => (JsonNode)v)]) };
    private static JsonObject Text() => new() { ["type"] = "string" };
    private static JsonObject Boolean() => new() { ["type"] = "boolean" };
    private static JsonObject Number(double min, double max) => new() { ["type"] = "number", ["minimum"] = min, ["maximum"] = max };
}
