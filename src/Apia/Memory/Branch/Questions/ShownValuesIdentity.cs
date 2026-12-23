using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Apia.Identity;
using OneOf;

namespace Apia.Memory.Branch.Questions;

/// <summary>
/// An identity of results by all the values a caller can read; a result that may hide one gets a fresh id each time.
/// </summary>
public sealed class ShownValuesIdentity<T> : IdentityEnvelope<T>
{
    /// <summary>An identity of results by all the values a caller can read.</summary>
    public ShownValuesIdentity()
        : this(
            new Lazy<JsonSerializerOptions>(JsonOptions),
            new ConcurrentDictionary<Type, Action<Utf8JsonWriter, object>>()
        )
    {
    }

    private ShownValuesIdentity(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<Type, Action<Utf8JsonWriter, object>> writings
    )
        : base(
            new AsIdentity<T>(result =>
                new BytesIdentity()
                    .Of(
                        ShownValues(jsonOptions, writings, result)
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
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<Type, Action<Utf8JsonWriter, object>> writings, object? result
    )
    {
        var shownValues = new ArrayBufferWriter<byte>();
        byte[] values;
        try
        {
            // The writer throws past a depth of 1 000, so a result that leads back to itself ends here.
            using (var json = new Utf8JsonWriter(shownValues))
                WriteValue(jsonOptions, writings, json, result);
            values = shownValues.WrittenSpan.ToArray();
        }
        catch (Exception)
        {
            values = Guid.NewGuid()
                .ToByteArray();
        }
        return values;
    }

    /// <summary>Writes the value: a union as the outcome it holds, any other as its class is written.</summary>
    private static void WriteValue(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<Type, Action<Utf8JsonWriter, object>> writings, Utf8JsonWriter json, object? value
    )
    {
        // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
        if (IsAbsent(value))
            json.WriteNullValue();
        else if (value is IOneOf union)
            WriteElements(jsonOptions, writings, json, new[] { union.Index, union.Value });
        else
            writings.GetOrAdd(
                value.GetType(),
                given =>
                    Writing(
                        jsonOptions,
                        writings,
                        jsonOptions.Value.GetTypeInfo(given)
                    )
            )(json, value);
#pragma warning restore STRICT1022
    }

    /// <summary>
    /// What writes values of this shape: objects by their members, collections by their elements, those that may hide
    /// something as fresh values.
    /// </summary>
    private static Action<Utf8JsonWriter, object> Writing(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<Type, Action<Utf8JsonWriter, object>> writings, JsonTypeInfo shape
    )
    {
        var members = shape.Properties
            .SelectMany(member => ReadableMembers(shape.Type, member))
            .ToList();
        var hidesState = new HidesState(
            shape.Type,
            members.Select(member => member.Source)
        );
        return IsPlain(shape, hidesState, jsonOptions.Value)
            ? (json, value) => JsonSerializer.Serialize(json, value, shape)
            : shape.Kind == JsonTypeInfoKind.None
                || IsGrouping(shape.Type)
                || shape.Kind == JsonTypeInfoKind.Object && members.Count == 0
                || hidesState.Holds()
                ? (json, _) => WriteFreshValue(json)
                : shape.Kind == JsonTypeInfoKind.Object
                    ? (json, value) => WriteMembers(jsonOptions, writings, json, value, members)
                    // System.Text.Json reads every other kind as an IEnumerable.
#pragma warning disable STRICT1021
                    : (json, value) => WriteElements(jsonOptions, writings, json, (IEnumerable)value);
#pragma warning restore STRICT1021
    }

    private static void WriteMembers(
        Lazy<JsonSerializerOptions> jsonOptions,
        ConcurrentDictionary<Type, Action<Utf8JsonWriter, object>> writings,
        Utf8JsonWriter json,
        object value,
        IReadOnlyList<ReadableMember> members
    )
    {
        json.WriteStartObject();
        foreach (var member in members)
        {
            json.WritePropertyName(member.Source.Name);
            WriteValue(
                jsonOptions,
                writings,
                json,
                member.HolderAsValue(value)
            );
        }
        json.WriteEndObject();
    }

    private static void WriteElements(
        Lazy<JsonSerializerOptions> jsonOptions, ConcurrentDictionary<Type, Action<Utf8JsonWriter, object>> writings, Utf8JsonWriter json, IEnumerable elements
    )
    {
        json.WriteStartArray();
        foreach (var element in elements)
            WriteValue(jsonOptions, writings, json, element);
        json.WriteEndArray();
    }

    /// <summary>Whether the given value is absent.</summary>
    // System.Text.Json hands the value of a property that holds none as null.
#pragma warning disable STRICT1016
    private static bool IsAbsent([NotNullWhen(false)] object? value) => value is null;
#pragma warning restore STRICT1016

    /// <summary>Writes a value that equals none.</summary>
    private static void WriteFreshValue(Utf8JsonWriter json) =>
        json.WriteStringValue(
            Guid.NewGuid()
        );

    /// <summary>The member where a caller can read it, one that JSON ignores included.</summary>
    // System.Text.Json gives no getter for a member it ignores, and names a member by a wider interface.
#pragma warning disable STRICT1022
    private static IEnumerable<ReadableMember> ReadableMembers(Type holder, JsonPropertyInfo member) =>
        member.AttributeProvider is MemberInfo source
            && (member.Get is { } || source is FieldInfo or PropertyInfo { GetMethod.IsPublic: true })
            ? [
                new ReadableMember(
                    source,
                    member.Get is { } read
                        ? read
                        : IgnoredValue(holder, source)
                )
            ]
            : [];
#pragma warning restore STRICT1022

    /// <summary>What reads the member of an object.</summary>
    private static Func<object, object?> IgnoredValue(Type holder, MemberInfo source)
    {
        var value = Expression.Parameter(
            typeof(object),
            "value"
        );
        return Expression.Lambda<Func<object, object?>>(
            Expression.Convert(
                Expression.MakeMemberAccess(
                    Expression.Convert(value, holder),
                    source
                ),
                typeof(object)
            ),
            value
        ).Compile(preferInterpretation: true);
    }

    /// <summary>Whether JSON writes all that every such value holds, as its members are declared.</summary>
    private static bool IsPlain(JsonTypeInfo shape, IFact hidesState, JsonSerializerOptions options) =>
        IsSingleValue(shape)
            || shape.Kind == JsonTypeInfoKind.Object
                && shape.Properties.Count > 0
                && shape.Properties.All(member => IsWrittenWhole(member, options))
                && !hidesState.Holds();

    /// <summary>Whether JSON always writes the member, as one value that shows all it holds.</summary>
    // System.Text.Json marks a member without a getter, a converter or a condition by null.
#pragma warning disable STRICT1016
    private static bool IsWrittenWhole(JsonPropertyInfo member, JsonSerializerOptions options) =>
        member is { Get: not null, CustomConverter: null, ShouldSerialize: null }
            && member.PropertyType.IsSealed
            && IsSingleValue(
                options.GetTypeInfo(member.PropertyType)
            );
#pragma warning restore STRICT1016

    /// <summary>Whether a converter of System.Text.Json itself writes such a value as one JSON value.</summary>
    // A converter of an app may leave out what a caller can read, and its class alone tells it apart.
#pragma warning disable STRICT1022
    private static bool IsSingleValue(JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.None
            && shape.Converter.GetType().Assembly == typeof(JsonSerializer).Assembly;
#pragma warning restore STRICT1022

    /// <summary>Whether such a value keeps a key beside its elements, which enumerating them leaves out.</summary>
    private static bool IsGrouping(Type given) =>
        given
            .GetInterfaces()
            .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IGrouping<,>));

    /// <summary>A member a caller can read, and what reads it of an object.</summary>
    private sealed record ReadableMember(MemberInfo Source, Func<object, object?> HolderAsValue);
}
