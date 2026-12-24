using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A converter that writes a length in whole metres.</summary>
public sealed class WholeMetresConverter : JsonConverter<Length>
{
    private const int CENTIMETRES_PER_METRE = 100;

    public override Length Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetInt32() * CENTIMETRES_PER_METRE);

    public override void Write(Utf8JsonWriter writer, Length value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value.Centimetres / CENTIMETRES_PER_METRE);
}
