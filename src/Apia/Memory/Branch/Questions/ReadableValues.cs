using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using OneOf;

namespace Apia.Memory.Branch.Questions;

/// <summary>The values a caller can read, by the equality of their class or by its shape; how to write a class is kept.</summary>
// It keeps nothing of a value, so one serves every answer of a memory.
public sealed class ReadableValues : IShownValues
{
    private readonly KnownWritings known = new(
        new Lazy<JsonSerializerOptions>(JsonOptions),
        new Lazy<JsonSerializerOptions>(NothingRequiringOptions),
        new ConcurrentDictionary<Type, Action<ResultJson, object>>()
    );

    public byte[] Bytes<T>(T result, Func<Type, object, Guid> sharedId)
    {
        var shownValues = new ArrayBufferWriter<byte>();
        byte[] values;
        try
        {
            // The writer throws past a depth of 1 000, so a result that leads back to itself ends here.
            using (var json = new Utf8JsonWriter(shownValues))
                WriteValue(
                    known,
                    new ResultJson(json, sharedId),
                    result
                );
            values = shownValues.WrittenSpan.ToArray();
        }
        catch (Exception)
        {
            values = Guid.NewGuid()
                .ToByteArray();
        }
        return values;
    }

    /// <summary>The options of JSON, fields counting beside properties.</summary>
    private static JsonSerializerOptions JsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerOptions.Default) { IncludeFields = true };
        // Read-only options keep what they find out about a value.
        options.MakeReadOnly();
        return options;
    }

    /// <summary>The same options, by which no class requires a member.</summary>
    private static JsonSerializerOptions NothingRequiringOptions()
    {
        var options = new JsonSerializerOptions
        {
            IncludeFields = true,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RequireNoMember } }
        };
        options.MakeReadOnly();
        return options;
    }

    private static void RequireNoMember(JsonTypeInfo shape)
    {
        foreach (var member in shape.Properties)
            member.IsRequired = false;
    }

    /// <summary>The shape by which JSON writes a class.</summary>
    private static JsonTypeInfo Shape(KnownWritings known, Type given)
    {
        JsonTypeInfo shape;
        try
        {
            shape = known.JsonOptions.Value.GetTypeInfo(given);
        }
        catch (InvalidOperationException)
        {
            // System.Text.Json refuses a class that requires a member it ignores. Options with a resolver of their own
            // share none of its cache and take longer, so they serve such a class alone.
            shape = known.NothingRequiringOptions.Value.GetTypeInfo(given);
        }
        return shape;
    }

    /// <summary>Writes the value as its class is written.</summary>
    private static void WriteValue(KnownWritings known, ResultJson target, object? value)
    {
        if (IsAbsent(value))
            target.Writer.WriteNullValue();
        else
            known.ByClass.GetOrAdd(
                // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
                value.GetType(),
#pragma warning restore STRICT1022
                static (given, all) => Writing(all, given),
                known
            )(target, value);
    }

    /// <summary>What writes the values of a class: by the equality it defines, as a union, or by its shape.</summary>
    private static Action<ResultJson, object> Writing(KnownWritings known, Type given) =>
        new DefinesEquality(given)
            .Holds()
                ? SharedIdWriting(given)
                : given.IsAssignableTo(typeof(IOneOf))
                    ? UnionWriting(known, given)
                    : ShapeWriting(
                        known,
                        Shape(known, given)
                    );

    /// <summary>What writes unions, each as the outcome it holds.</summary>
    private static Action<ResultJson, object> UnionWriting(KnownWritings known, Type given) =>
        new HidesState(given, [])
            .Holds()
                ? FreshWriting()
                : NamedWriting(
                    given,
                    // The class of the value is one of the unions.
#pragma warning disable STRICT1021
                    (target, value) => WriteUnion(known, target, (IOneOf)value)
#pragma warning restore STRICT1021
                );

    /// <summary>
    /// What writes values of this shape: objects by their members, collections by their elements, those that may hide
    /// something as fresh values.
    /// </summary>
    private static Action<ResultJson, object> ShapeWriting(KnownWritings known, JsonTypeInfo shape)
    {
        var members = shape.Properties
            .SelectMany(member => ReadableMembers(shape.Type, member))
            .ToList();
        var hidesState = new HidesState(
            shape.Type,
            members.Select(member => member.Source)
        );
        return IsSdkObject(shape)
            ? SdkObjectWriting(shape.Type)
            : IsPlain(known, shape, hidesState)
                ? NamedWriting(
                    shape.Type,
                    (target, value) => JsonSerializer.Serialize(target.Writer, value, shape)
                )
                : shape.Kind == JsonTypeInfoKind.None
                    || (shape.Kind == JsonTypeInfoKind.Object ? members.Count == 0 : LeavesOutValues(shape.Type))
                    || hidesState.Holds()
                    ? FreshWriting()
                    : shape.Kind == JsonTypeInfoKind.Object
                        ? NamedWriting(
                            shape.Type,
                            (target, value) => WriteMembers(known, target, value, members)
                        )
                        // A value that streams its elements refuses the cast, and so gets a fresh id.
#pragma warning disable STRICT1021
                        : ElementsWriting(
                            shape.Type,
                            (target, value) => WriteElements(known, target, (IEnumerable)value)
                        );
#pragma warning restore STRICT1021
    }

    /// <summary>What writes collections: those of an app by their class too, for a query may pick any of the SDK.</summary>
    private static Action<ResultJson, object> ElementsWriting(Type given, Action<ResultJson, object> inner) =>
        new IsWrittenByHand(given)
            .Holds()
                ? NamedWriting(given, inner)
                : inner;

    /// <summary>What writes objects of the SDK by their equality, and others or those derived from one as fresh.</summary>
    // Their members may leave out what they hold, and an equality of the SDK knows nothing of what an app adds.
    private static Action<ResultJson, object> SdkObjectWriting(Type given) =>
        new IsFromSdk(given)
            .Holds()
            && given.GetInterfaces()
                .Any(shape =>
                    shape.IsGenericType
                        && shape.GetGenericTypeDefinition() == typeof(IEquatable<>)
                        && shape.GetGenericArguments()[0] == given
                )
                ? SharedIdWriting(given)
                : FreshWriting();

    /// <summary>What writes the name of the class ahead of each value, for a caller can tell two classes apart.</summary>
    private static Action<ResultJson, object> NamedWriting(Type given, Action<ResultJson, object> inner)
    {
        var name = JsonEncodedText.Encode($"{given}");
        return (target, value) =>
        {
            target.Writer.WriteStartArray();
            target.Writer.WriteStringValue(name);
            inner(target, value);
            target.Writer.WriteEndArray();
        };
    }

    /// <summary>What writes the one id that all equal values of the class share.</summary>
    private static Action<ResultJson, object> SharedIdWriting(Type given) =>
        NamedWriting(
            given,
            (target, value) =>
                target.Writer.WriteStringValue(
                    target.SharedId(given, value)
                )
        );

    /// <summary>What writes each value as one that equals none.</summary>
    private static Action<ResultJson, object> FreshWriting() =>
        (target, _) =>
            target.Writer.WriteStringValue(
                Guid.NewGuid()
            );

    private static void WriteUnion(KnownWritings known, ResultJson target, IOneOf union) =>
        WriteElements(known, target, new[] { union.Index, union.Value });

    private static void WriteMembers(
        KnownWritings known, ResultJson target, object value, IReadOnlyList<ReadableMember> members
    )
    {
        target.Writer.WriteStartObject();
        foreach (var member in members)
        {
            target.Writer.WritePropertyName(member.Source.Name);
            WriteValue(
                known,
                target,
                member.HolderAsMemberValue(value)
            );
        }
        target.Writer.WriteEndObject();
    }

    private static void WriteElements(KnownWritings known, ResultJson target, IEnumerable elements)
    {
        target.Writer.WriteStartArray();
        foreach (var element in elements)
            WriteValue(known, target, element);
        target.Writer.WriteEndArray();
    }

    /// <summary>Whether the given value is absent.</summary>
    // System.Text.Json hands the value of a property that holds none as null.
#pragma warning disable STRICT1016
    private static bool IsAbsent([NotNullWhen(false)] object? value) => value is null;
#pragma warning restore STRICT1016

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
    private static bool IsPlain(KnownWritings known, JsonTypeInfo shape, IFact hidesState) =>
        IsSingleValue(shape)
            || shape.Kind == JsonTypeInfoKind.Object
                && shape.Properties.Count > 0
                && shape.Properties.All(member => IsWrittenWhole(known, member))
                && !hidesState.Holds();

    /// <summary>Whether JSON always writes the member, as one value that shows all it holds.</summary>
    // System.Text.Json marks a member without a getter, a converter or a condition by null.
#pragma warning disable STRICT1016
    private static bool IsWrittenWhole(KnownWritings known, JsonPropertyInfo member) =>
        member is { Get: not null, CustomConverter: null, ShouldSerialize: null }
            && member.PropertyType.IsSealed
            && IsSingleValue(
                Shape(
                    known,
                    WithoutNullable(member.PropertyType)
                )
            );
#pragma warning restore STRICT1016

    /// <summary>Whether a converter of System.Text.Json itself writes such a value as one JSON value.</summary>
    // A converter of an app may leave out what a caller can read, and its class alone tells it apart.
#pragma warning disable STRICT1022
    private static bool IsSingleValue(JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.None
            && shape.Converter.GetType().Assembly == typeof(JsonSerializer).Assembly;
#pragma warning restore STRICT1022

    /// <summary>The class of the value where it may be left out, or the class itself.</summary>
    // System.Text.Json writes such a value by the converter of its class, yet names a converter of its own.
    private static Type WithoutNullable(Type given) =>
        given.IsGenericType && given.GetGenericTypeDefinition() == typeof(Nullable<>)
            ? given.GetGenericArguments()[0]
            : given;

    /// <summary>
    /// Whether the SDK brings the object or a class it derives from, save pairs and tuples, whose members show all.
    /// </summary>
    private static bool IsSdkObject(JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.Object
            && HasSdkPart(shape.Type)
            && !shape.Type.IsAssignableTo(typeof(ITuple))
            && shape.Type != typeof(DictionaryEntry)
            && !(shape.Type.IsGenericType && shape.Type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>));

    /// <summary>Whether the SDK brings the class or one it derives from, save those that every class derives from.</summary>
    // System.Type answers null for the base of object.
    private static bool HasSdkPart(Type given) =>
        given.BaseType is { } parent
            && given != typeof(ValueType)
            && (
                new IsFromSdk(given)
                    .Holds()
                    || HasSdkPart(parent)
            );

    /// <summary>Whether such a collection keeps values beside its elements: a key, attributes, or named values.</summary>
    // A collection without a count and without a class for its elements, such as a node of XML, is more than a list.
    private static bool LeavesOutValues(Type given) =>
        given.IsAssignableTo(typeof(NameObjectCollectionBase))
            || !given.IsAssignableTo(typeof(ICollection))
                && !given
                    .GetInterfaces()
                    .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            || given
                .GetInterfaces()
                .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IGrouping<,>));

    /// <summary>A member a caller can read, and what reads it of an object.</summary>
    private sealed record ReadableMember(MemberInfo Source, Func<object, object?> HolderAsMemberValue);

    /// <summary>What is written on: the JSON of one result, and what gives equal values of a class their id.</summary>
    private sealed record ResultJson(Utf8JsonWriter Writer, Func<Type, object, Guid> SharedId);

    /// <summary>What was found out so far: how each class is written.</summary>
    private sealed record KnownWritings(
        Lazy<JsonSerializerOptions> JsonOptions,
        Lazy<JsonSerializerOptions> NothingRequiringOptions,
        ConcurrentDictionary<Type, Action<ResultJson, object>> ByClass
    );
}
