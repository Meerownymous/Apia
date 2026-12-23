using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A converter that writes a number in whole hundreds.</summary>
public sealed class WholeHundredsConverter : JsonConverter<int>
{
    private const int HUNDRED = 100;

    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetInt32() * HUNDRED;

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value / HUNDRED);
}
