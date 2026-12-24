using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A converter that writes a weight in whole kilograms.</summary>
public sealed class WholeKilogramsConverter : JsonConverter<Weight>
{
    private const int GRAMS_PER_KILOGRAM = 1000;

    public override Weight Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetInt32() * GRAMS_PER_KILOGRAM);

    public override void Write(Utf8JsonWriter writer, Weight value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value.Grams / GRAMS_PER_KILOGRAM);
}
