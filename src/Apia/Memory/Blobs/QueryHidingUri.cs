using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apia.Memory.Blobs;

/// <summary>Address that prints itself without its query.</summary>
/// <remarks><see cref="Uri.AbsoluteUri"/> and JSON have the query.</remarks>
// A string interpolation prints an address through ISpanFormattable and not through ToString.
[JsonConverter(typeof(WholeAddressConverter))]
public sealed class QueryHidingUri(Uri address) : Uri(address.OriginalString), ISpanFormattable
{
    public override string ToString() => GetLeftPart(UriPartial.Path);

    bool ISpanFormattable.TryFormat(
        Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider
    ) =>
        destination.TryWrite($"{ToString()}", out charsWritten);

    /// <summary>Converter that writes the address as one text, with its query.</summary>
    private sealed class WholeAddressConverter : JsonConverter<QueryHidingUri>
    {
        public override QueryHidingUri Read(ref Utf8JsonReader reader, Type converted, JsonSerializerOptions options) =>
            throw new NotSupportedException("This converter writes.");

        public override void Write(Utf8JsonWriter writer, QueryHidingUri value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.OriginalString);
    }
}
