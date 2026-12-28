using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Apia.Null;
using OneOf;

namespace Apia.Memory.Branch.Questions;

/// <summary>Values of a result that a caller can read.</summary>
public sealed class ReadableValues : IShownValues
{
    private readonly KnownWritings known = new(
        new Lazy<JsonSerializerOptions>(OptionsWithFields),
        new Lazy<JsonSerializerOptions>(OptionsWithoutRequiredMembers),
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

    private static JsonSerializerOptions OptionsWithFields()
    {
        var options = new JsonSerializerOptions(JsonSerializerOptions.Default) { IncludeFields = true };
        // Read-only options keep what they find out about a value.
        options.MakeReadOnly();
        return options;
    }

    private static JsonSerializerOptions OptionsWithoutRequiredMembers()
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

    private static JsonTypeInfo MembersAndKind(KnownWritings known, Type given)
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

    private static void WriteValue<T>(KnownWritings known, ResultJson target, T value)
    {
        // System.Text.Json hands over null for a property that holds none.
        if (value is { } present)
            known.ByClass.GetOrAdd(
                // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
                present.GetType(),
#pragma warning restore STRICT1022
                static (given, all) => WritingOfClass(all, given),
                known
            )(target, present);
        else
            target.Writer.WriteNullValue();
    }

    private static Action<ResultJson, object> WritingOfClass(KnownWritings known, Type given) =>
        new DefinesEquality(given)
            .Holds()
                ? SharedIdWriting(given)
                : given.IsAssignableTo(typeof(IOneOf))
                    ? UnionWriting(known, given)
                    : ShapeWriting(
                        known,
                        MembersAndKind(known, given)
                    );

    private static Action<ResultJson, object> UnionWriting(KnownWritings known, Type given) =>
        new HidesState(given, [])
            .Holds()
                ? FreshWriting()
                : NamedWriting(
                    given,
                    // One map writes values of any class, and this class is one of the unions.
#pragma warning disable STRICT1021
                    (target, value) => WriteUnion(known, target, (IOneOf)value)
#pragma warning restore STRICT1021
                );

    private static Action<ResultJson, object> ShapeWriting(KnownWritings known, JsonTypeInfo shape)
    {
        // A value that may hide something is written as a new one each time, so it equals no other.
        var members = shape.Properties
            .SelectMany(member => ReadableMembers(known, shape.Type, member))
            .ToList();
        var hidesState = new HidesState(
            shape.Type,
            members.Select(member => member.Source)
        );
        return IsSdkObject(shape)
            ? SdkObjectWriting(shape.Type)
            : IsWrittenWhole(known, shape, hidesState)
                ? NamedWriting(
                    shape.Type,
                    (target, value) => JsonSerializer.Serialize(target.Writer, value, shape)
                )
                : shape.Kind == JsonTypeInfoKind.None
                    || (shape.Kind == JsonTypeInfoKind.Object ? members.Count == 0 : HoldsMoreThanElements(shape.Type))
                    || hidesState.Holds()
                    ? FreshWriting()
                    : shape.Kind == JsonTypeInfoKind.Object
                        ? NamedWriting(
                            shape.Type,
                            (target, value) => WriteMembers(target, value, members)
                        )
                        // One map writes values of any class. One that streams its elements refuses the cast, and so gets a fresh id.
#pragma warning disable STRICT1021
                        : ElementsWriting(
                            shape.Type,
                            (target, value) => WriteElements(known, target, (IEnumerable)value)
                        );
#pragma warning restore STRICT1021
    }

    private static Action<ResultJson, object> ElementsWriting(Type given, Action<ResultJson, object> inner) =>
        // A query may answer with any collection of the SDK, so the class of such a collection does not count.
        new IsWrittenByHand(given)
            .Holds()
                ? NamedWriting(given, inner)
                : inner;

    private static Action<ResultJson, object> SdkObjectWriting(Type given) =>
        // Members of an SDK object may leave out what it holds, and an equality of the SDK knows nothing of what an app adds.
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

    private static Action<ResultJson, object> NamedWriting(Type given, Action<ResultJson, object> inner)
    {
        // A caller can tell two classes apart, even where both hold the same values.
        var name = JsonEncodedText.Encode($"{given}");
        return (target, value) =>
        {
            target.Writer.WriteStartArray();
            target.Writer.WriteStringValue(name);
            inner(target, value);
            target.Writer.WriteEndArray();
        };
    }

    private static Action<ResultJson, object> SharedIdWriting(Type given) =>
        NamedWriting(
            given,
            (target, value) =>
                target.Writer.WriteStringValue(
                    target.SharedId(given, value)
                )
        );

    private static Action<ResultJson, object> FreshWriting() =>
        (target, _) =>
            target.Writer.WriteStringValue(Guid.NewGuid());

    private static void WriteUnion(KnownWritings known, ResultJson target, IOneOf union) =>
        WriteElements(known, target, new[] { union.Index, union.Value });

    private static void WriteMembers(
        ResultJson target, object value, IReadOnlyList<ReadableMember> members
    )
    {
        target.Writer.WriteStartObject();
        foreach (var member in members)
        {
            target.Writer.WritePropertyName(member.Source.Name);
            member.MemberWriting(target, value);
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

#pragma warning disable STRICT1022
    private static IEnumerable<ReadableMember> ReadableMembers(KnownWritings known, Type holder, JsonPropertyInfo member) =>
        // System.Text.Json gives no getter for a member it ignores, and names a member by a wider interface.
        member.AttributeProvider is MemberInfo source
            && (member.Get is { } || source is FieldInfo or PropertyInfo { GetMethod.IsPublic: true })
            ? [
                new ReadableMember(
                    source,
                    member.Get is { } read
                        ? ValueWriting(known, read)
                        : IgnoredWriting(known, holder, source)
                )
            ]
            : [];
#pragma warning restore STRICT1022

    private static Action<ResultJson, object> IgnoredWriting(KnownWritings known, Type holder, MemberInfo source)
    {
        var value = Expression.Parameter(
            typeof(object),
            "value"
        );
        return ValueWriting(
            known,
            Expression.Lambda<Func<object, object?>>(
                Expression.Convert(
                    Expression.MakeMemberAccess(
                        Expression.Convert(value, holder),
                        source
                    ),
                    typeof(object)
                ),
                value
            ).Compile(preferInterpretation: true)
        );
    }

    private static Action<ResultJson, object> ValueWriting<T>(KnownWritings known, Func<object, T> holderAsValue) =>
        (target, holder) =>
            WriteValue(
                known,
                target,
                holderAsValue(holder)
            );

    private static bool IsWrittenWhole(KnownWritings known, JsonTypeInfo shape, IFact hidesState) =>
        IsSingleValue(shape)
            || shape.Kind == JsonTypeInfoKind.Object
                && shape.Properties.Count > 0
                && shape.Properties.All(member => IsMemberWrittenWhole(known, member))
                && !hidesState.Holds();

    private static bool IsMemberWrittenWhole(KnownWritings known, JsonPropertyInfo member) =>
        // System.Text.Json marks a member without a getter, a converter or a condition by null.
        new NullFallback<Func<object, object?>, bool>(member.Get, _ => true, () => false)
            .Value()
            && !new object?[] { member.CustomConverter, member.ShouldSerialize }
                .OfType<object>()
                .Any()
            && member.PropertyType.IsSealed
            && IsSingleValue(
                MembersAndKind(
                    known,
                    WithoutNullable(member.PropertyType)
                )
            );

#pragma warning disable STRICT1022
    private static bool IsSingleValue(JsonTypeInfo shape) =>
        // A converter of an app may leave out what a caller can read, and its class alone tells it apart.
        shape.Kind == JsonTypeInfoKind.None
            && shape.Converter.GetType().Assembly == typeof(JsonSerializer).Assembly;
#pragma warning restore STRICT1022

    private static Type WithoutNullable(Type given) =>
        // System.Text.Json writes such a value by the converter of its class, yet names a converter of its own.
        given.IsGenericType && given.GetGenericTypeDefinition() == typeof(Nullable<>)
            ? given.GetGenericArguments()[0]
            : given;

    private static bool IsSdkObject(JsonTypeInfo shape) =>
        // Pairs and tuples are left out, for their members show all they hold.
        shape.Kind == JsonTypeInfoKind.Object
            && HasSdkPart(shape.Type)
            && !shape.Type.IsAssignableTo(typeof(ITuple))
            && shape.Type != typeof(DictionaryEntry)
            && !(shape.Type.IsGenericType && shape.Type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>));

    private static bool HasSdkPart(Type given) =>
        // Every class derives from object, and every struct from ValueType, so these two are left out. System.Type
        // answers null for the base of object.
        given.BaseType is { } parent
            && given != typeof(ValueType)
            && (
                new IsFromSdk(given)
                    .Holds()
                    || HasSdkPart(parent)
            );

    private static bool HoldsMoreThanElements(Type given) =>
        // A collection without a count and without a class for its elements, such as a node of XML, is more than a
        // list.
        given.IsAssignableTo(typeof(NameObjectCollectionBase))
            || !given.IsAssignableTo(typeof(ICollection))
                && !given
                    .GetInterfaces()
                    .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            || given
                .GetInterfaces()
                .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IGrouping<,>));

    /// <summary>Member a caller can read, with how it is written.</summary>
    private sealed record ReadableMember(MemberInfo Source, Action<ResultJson, object> MemberWriting);

    /// <summary>JSON of one result while it is written.</summary>
    // Equal values of a class share one id.
    private sealed record ResultJson(Utf8JsonWriter Writer, Func<Type, object, Guid> SharedId);

    /// <summary>How each class met so far is written.</summary>
    private sealed record KnownWritings(
        Lazy<JsonSerializerOptions> JsonOptions,
        Lazy<JsonSerializerOptions> NothingRequiringOptions,
        ConcurrentDictionary<Type, Action<ResultJson, object>> ByClass
    );
}
