using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Apia.Identity;
using OneOf;

namespace Apia.Memory.Branch.Questions;

/// <summary>
/// An identity of results by the values they show, each value as what it is at run time; a result that shows none, or
/// that JSON refuses, gets a fresh id each time.
/// </summary>
public sealed class ShownValuesIdentity<T>()
    : IdentityEnvelope<T>(result =>
        new BytesIdentity()
            .Of(
                ShownValues(result)
            )
    )
{
    private static readonly JsonSerializerOptions JSON_OPTIONS = JsonOptions();
    private static readonly ConcurrentDictionary<JsonTypeInfo, bool> PLAIN_SHAPES = new();

    /// <summary>The options of JSON, fields counting beside properties.</summary>
    private static JsonSerializerOptions JsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerOptions.Default) { IncludeFields = true };
        // Read-only options keep what they find out about a value.
        options.MakeReadOnly();
        return options;
    }

    /// <summary>The values the result shows.</summary>
    private static byte[] ShownValues(object? result)
    {
        var shownValues = new ArrayBufferWriter<byte>();
        byte[] values;
        try
        {
            using (var json = new Utf8JsonWriter(shownValues))
                WriteValue(json, result);
            values = shownValues.WrittenSpan.ToArray();
        }
        catch (Exception)
        {
            values = Guid.NewGuid()
                .ToByteArray();
        }
        return values;
    }

    /// <summary>Writes the values this one shows: a union the outcome it holds, a collection its elements, an object its members.</summary>
    private static void WriteValue(Utf8JsonWriter json, object? value)
    {
        if (value is null)
            json.WriteNullValue();
        else if (value is IOneOf union)
            WriteElements(json, new[] { union.Index, union.Value });
        else
            WriteValue(
                json,
                value,
                JSON_OPTIONS.GetTypeInfo(
                    value.GetType()
                )
            );
    }

    private static void WriteValue(Utf8JsonWriter json, object value, JsonTypeInfo shape)
    {
        if (PLAIN_SHAPES.GetOrAdd(shape, IsPlain))
            JsonSerializer.Serialize(json, value, shape);
        else if (shape.Kind == JsonTypeInfoKind.Object && shape.Properties.Any(member => member.Get is not null))
            WriteMembers(json, value, shape);
        else if (shape.Kind != JsonTypeInfoKind.Object && value is IEnumerable elements && !IsGrouping(shape.Type))
            WriteElements(json, elements);
        else
            WriteFreshValue(json);
    }

    private static void WriteMembers(Utf8JsonWriter json, object value, JsonTypeInfo shape)
    {
        json.WriteStartObject();
        foreach (var member in shape.Properties)
            if (member.Get is { } read)
            {
                json.WritePropertyName(member.Name);
                WriteValue(
                    json,
                    read(value)
                );
            }
        json.WriteEndObject();
    }

    private static void WriteElements(Utf8JsonWriter json, IEnumerable elements)
    {
        json.WriteStartArray();
        foreach (var element in elements)
            WriteValue(json, element);
        json.WriteEndArray();
    }

    /// <summary>Writes a value that equals none.</summary>
    private static void WriteFreshValue(Utf8JsonWriter json) =>
        json.WriteStringValue(
            Guid.NewGuid()
        );

    /// <summary>Whether every such value shows all it holds as its members are declared.</summary>
    private static bool IsPlain(JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.None
            || shape.Kind == JsonTypeInfoKind.Object
                && shape.Properties.Any(member => member.Get is not null)
                && shape.Properties.All(member => IsSingleValue(member.PropertyType));

    /// <summary>Whether such a value is written as one JSON value, whatever it holds.</summary>
    private static bool IsSingleValue(Type given) =>
        given.IsSealed && JSON_OPTIONS.GetTypeInfo(given).Kind == JsonTypeInfoKind.None;

    /// <summary>Whether such a value keeps a key beside its elements, which enumerating them leaves out.</summary>
    private static bool IsGrouping(Type given) =>
        given
            .GetInterfaces()
            .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IGrouping<,>));
}
