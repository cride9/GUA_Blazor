using System.Text.Json.Serialization;

namespace StoryStudio.Models;

/// <summary>When everything happens, worked out from the recorded voices. Times are seconds from the start of the video.</summary>
public sealed record Timeline(double Duration, IReadOnlyList<ShotTiming> Shots);

public sealed record ShotTiming(double Start, double End, double VoiceStart, double VoiceEnd, IReadOnlyList<Word> Words, IReadOnlyList<double> Mouth);

/// <summary>Written as ["word", start, end], the way the renderer reads it.</summary>
[JsonConverter(typeof(WordConverter))]
public sealed record Word(string Text, double Start, double End);

public sealed class WordConverter : JsonConverter<Word>
{
    public override Word Read(ref System.Text.Json.Utf8JsonReader reader, Type type, System.Text.Json.JsonSerializerOptions options)
    {
        reader.Read(); var text = reader.GetString() ?? "";
        reader.Read(); var start = reader.GetDouble();
        reader.Read(); var end = reader.GetDouble();
        reader.Read();
        return new Word(text, start, end);
    }

    public override void Write(System.Text.Json.Utf8JsonWriter writer, Word word, System.Text.Json.JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        writer.WriteStringValue(word.Text);
        writer.WriteNumberValue(Math.Round(word.Start, 3));
        writer.WriteNumberValue(Math.Round(word.End, 3));
        writer.WriteEndArray();
    }
}
