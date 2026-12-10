using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Apia.Identity;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// An identity of results by the values they show, each value shown as the type it is; a result that shows none, or
/// that JSON refuses, gets a fresh id each time.
/// </summary>
public sealed class ShownValuesIdentity<T>()
    : IdentityEnvelope<T>(result =>
        new HashIdentity()
            .Of(
                ShownValues(result)
            )
    )
{
    private static readonly JsonSerializerOptions JSON_OPTIONS = JsonOptions();
    private static readonly ConcurrentDictionary<JsonTypeInfo, bool> PLAIN_TYPES = new();

    /// <summary>The options of JSON, fields counting beside properties, so that a tuple shows what it holds.</summary>
    private static JsonSerializerOptions JsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerOptions.Default) { IncludeFields = true };
        // Read-only options keep what they find out about a type.
        options.MakeReadOnly();
        return options;
    }

    /// <summary>The values the result shows.</summary>
    private static byte[] ShownValues(object? result)
    {
        var shown = new ArrayBufferWriter<byte>();
        byte[] values;
        try
        {
            using (var json = new Utf8JsonWriter(shown))
                WriteValue(json, result);
            values = shown.WrittenSpan.ToArray();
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

    private static void WriteValue(Utf8JsonWriter json, object value, JsonTypeInfo type)
    {
        if (PLAIN_TYPES.GetOrAdd(type, IsPlain))
            JsonSerializer.Serialize(json, value, type);
        else if (type.Kind == JsonTypeInfoKind.Object && type.Properties.Any(member => member.Get is not null))
            WriteMembers(json, value, type);
        else if (type.Kind != JsonTypeInfoKind.Object && value is IEnumerable elements && !IsGrouping(type.Type))
            WriteElements(json, elements);
        else
            WriteFreshValue(json);
    }

    private static void WriteMembers(Utf8JsonWriter json, object value, JsonTypeInfo type)
    {
        json.WriteStartObject();
        foreach (var member in type.Properties)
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

    /// <summary>Whether every value of the type shows all it holds as the types its members are declared with.</summary>
    private static bool IsPlain(JsonTypeInfo type) =>
        type.Kind == JsonTypeInfoKind.None
            || type.Kind == JsonTypeInfoKind.Object
                && type.Properties.Any(member => member.Get is not null)
                && type.Properties.All(member => IsSingleValue(member.PropertyType));

    /// <summary>Whether a value of the type is written as one JSON value, whatever it holds.</summary>
    private static bool IsSingleValue(Type type) =>
        type.IsSealed && JSON_OPTIONS.GetTypeInfo(type).Kind == JsonTypeInfoKind.None;

    /// <summary>Whether the type keeps a key beside its elements, which enumerating them leaves out.</summary>
    private static bool IsGrouping(Type type) =>
        type
            .GetInterfaces()
            .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IGrouping<,>));
}
