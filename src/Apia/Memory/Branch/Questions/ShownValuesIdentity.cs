using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Apia.Identity;
using OneOf;

namespace Apia.Memory.Branch.Questions;

/// <summary>
/// An identity of results by the values they show; a result that shows none, or that JSON refuses, gets a fresh id
/// each time.
/// </summary>
public sealed class ShownValuesIdentity<T> : IdentityEnvelope<T>
{
    /// <summary>An identity of results by the values they show.</summary>
    public ShownValuesIdentity()
        : this(
            new Lazy<JsonSerializerOptions>(JsonOptions),
            new ConcurrentDictionary<JsonTypeInfo, bool>()
        )
    {
    }

    private ShownValuesIdentity(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<JsonTypeInfo, bool> plainShapes
    )
        : base(
            new AsIdentity<T>(result =>
                new BytesIdentity()
                    .Of(
                        ShownValues(jsonOptions, plainShapes, result)
                    )
            )
        )
    {
    }

    /// <summary>The options of JSON, fields counting beside properties.</summary>
    private static JsonSerializerOptions JsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerOptions.Default) { IncludeFields = true };
        // Read-only options keep what they find out about a value.
        options.MakeReadOnly();
        return options;
    }

    /// <summary>The values the result shows.</summary>
    private static byte[] ShownValues(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<JsonTypeInfo, bool> plainShapes, object? result
    )
    {
        var shownValues = new ArrayBufferWriter<byte>();
        byte[] values;
        try
        {
            using (var json = new Utf8JsonWriter(shownValues))
                WriteValue(jsonOptions, plainShapes, json, result);
            values = shownValues.WrittenSpan.ToArray();
        }
        catch (Exception)
        {
            values = Guid.NewGuid()
                .ToByteArray();
        }
        return values;
    }

    /// <summary>
    /// Writes the values this one shows: a union the outcome it holds, a collection its elements, an object its
    /// members.
    /// </summary>
    private static void WriteValue(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<JsonTypeInfo, bool> plainShapes, Utf8JsonWriter json, object? value
    )
    {
        // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
        if (IsAbsent(value))
            json.WriteNullValue();
        else if (value is IOneOf union)
            WriteElements(jsonOptions, plainShapes, json, new[] { union.Index, union.Value });
        else
            WriteValue(
                jsonOptions,
                plainShapes,
                json,
                value,
                jsonOptions.Value.GetTypeInfo(
                    value.GetType()
                )
            );
#pragma warning restore STRICT1022
    }

    private static void WriteValue(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<JsonTypeInfo, bool> plainShapes, Utf8JsonWriter json, object value, JsonTypeInfo shape
    )
    {
        if (plainShapes.GetOrAdd(shape, IsPlain, jsonOptions.Value))
            JsonSerializer.Serialize(json, value, shape);
        else if (shape.Kind == JsonTypeInfoKind.Object && shape.Properties.Any(HasGetter))
            WriteMembers(jsonOptions, plainShapes, json, value, shape);
        // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
        else if (shape.Kind != JsonTypeInfoKind.Object && value is IEnumerable elements && !IsGrouping(shape.Type))
#pragma warning restore STRICT1022
            WriteElements(jsonOptions, plainShapes, json, elements);
        else
            WriteFreshValue(json);
    }

    private static void WriteMembers(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<JsonTypeInfo, bool> plainShapes, Utf8JsonWriter json, object value, JsonTypeInfo shape
    )
    {
        json.WriteStartObject();
        foreach (var member in shape.Properties)
            if (member.Get is { } read)
            {
                json.WritePropertyName(member.Name);
                WriteValue(
                    jsonOptions,
                    plainShapes,
                    json,
                    read(value)
                );
            }
        json.WriteEndObject();
    }

    private static void WriteElements(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<JsonTypeInfo, bool> plainShapes, Utf8JsonWriter json, IEnumerable elements
    )
    {
        json.WriteStartArray();
        foreach (var element in elements)
            WriteValue(jsonOptions, plainShapes, json, element);
        json.WriteEndArray();
    }

    /// <summary>Whether the given value is absent.</summary>
    // System.Text.Json hands the value of a property that holds none as null.
#pragma warning disable STRICT1016
    private static bool IsAbsent([NotNullWhen(false)] object? value) => value is null;
#pragma warning restore STRICT1016

    /// <summary>Whether the property can be read.</summary>
    // System.Text.Json marks a property without a getter by a null Get.
#pragma warning disable STRICT1016
    private static bool HasGetter(JsonPropertyInfo member) => member.Get is not null;
#pragma warning restore STRICT1016

    /// <summary>Writes a value that equals none.</summary>
    private static void WriteFreshValue(Utf8JsonWriter json) =>
        json.WriteStringValue(
            Guid.NewGuid()
        );

    /// <summary>Whether every such value shows all it holds as its members are declared.</summary>
    private static bool IsPlain(JsonTypeInfo shape, JsonSerializerOptions options) =>
        shape.Kind == JsonTypeInfoKind.None
            || shape.Kind == JsonTypeInfoKind.Object
                && shape.Properties.Any(HasGetter)
                && shape.Properties.All(member => IsSingleValue(member.PropertyType, options));

    /// <summary>Whether such a value is written as one JSON value, whatever it holds.</summary>
    private static bool IsSingleValue(Type given, JsonSerializerOptions options) =>
        given.IsSealed && options.GetTypeInfo(given).Kind == JsonTypeInfoKind.None;

    /// <summary>Whether such a value keeps a key beside its elements, which enumerating them leaves out.</summary>
    private static bool IsGrouping(Type given) =>
        given
            .GetInterfaces()
            .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IGrouping<,>));
}
