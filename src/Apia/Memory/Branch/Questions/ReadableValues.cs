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

    /// <summary>JSON options that include fields.</summary>
    private static JsonSerializerOptions JsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerOptions.Default) { IncludeFields = true };
        // Read-only options keep what they find out about a value.
        options.MakeReadOnly();
        return options;
    }

    /// <summary>JSON options for a class that requires a member JSON ignores.</summary>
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

    /// <summary>Members and kind that JSON finds in a class.</summary>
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

    /// <summary>Writes the value the way its class needs.</summary>
    private static void WriteValue<T>(KnownWritings known, ResultJson target, T value)
    {
        // System.Text.Json hands over null for a property that holds none.
        if (value is { } present)
            known.ByClass.GetOrAdd(
                // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
                present.GetType(),
#pragma warning restore STRICT1022
                static (given, all) => Writing(all, given),
                known
            )(target, present);
        else
            target.Writer.WriteNullValue();
    }

    /// <summary>How values of the class are written.</summary>
    // An Equals of its own comes first, then a union, then the members.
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

    /// <summary>How a union is written: as its case.</summary>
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

    /// <summary>How objects, collections and single values are written.</summary>
    // A value that may hide something is written as a new one each time, so it equals no other.
    private static Action<ResultJson, object> ShapeWriting(KnownWritings known, JsonTypeInfo shape)
    {
        var members = shape.Properties
            .SelectMany(member => ReadableMembers(known, shape.Type, member))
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

    /// <summary>How a collection is written: by its elements.</summary>
    // The name of the class is written only for a collection of an app.
    private static Action<ResultJson, object> ElementsWriting(Type given, Action<ResultJson, object> inner) =>
        // A query may answer with any collection of the SDK, so the class of such a collection does not count.
        new IsWrittenByHand(given)
            .Holds()
                ? NamedWriting(given, inner)
                : inner;

    /// <summary>How an SDK object is written: by its IEquatable, or as a new one each time.</summary>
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

    /// <summary>Writing with the class name ahead.</summary>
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

    /// <summary>How values with their own Equals are written: equal ones by one id.</summary>
    private static Action<ResultJson, object> SharedIdWriting(Type given) =>
        NamedWriting(
            given,
            (target, value) =>
                target.Writer.WriteStringValue(
                    target.SharedId(given, value)
                )
        );

    /// <summary>How a value that equals no other is written: by a new id.</summary>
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

    /// <summary>Member, if a caller can read it.</summary>
    // A member that JSON ignores counts too.
    // System.Text.Json gives no getter for a member it ignores, and names a member by a wider interface.
#pragma warning disable STRICT1022
    private static IEnumerable<ReadableMember> ReadableMembers(KnownWritings known, Type holder, JsonPropertyInfo member) =>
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

    /// <summary>How the member of an object is written, if JSON ignores it.</summary>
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

    /// <summary>How the value is written that the function reads from an object.</summary>
    private static Action<ResultJson, object> ValueWriting<T>(KnownWritings known, Func<object, T> holderAsValue) =>
        (target, holder) =>
            WriteValue(
                known,
                target,
                holderAsValue(holder)
            );

    /// <summary>Whether JSON shows everything such a value has.</summary>
    private static bool IsPlain(KnownWritings known, JsonTypeInfo shape, IFact hidesState) =>
        IsSingleValue(shape)
            || shape.Kind == JsonTypeInfoKind.Object
                && shape.Properties.Count > 0
                && shape.Properties.All(member => IsWrittenWhole(known, member))
                && !hidesState.Holds();

    /// <summary>Whether JSON shows everything the member has.</summary>
    // System.Text.Json marks a member without a getter, a converter or a condition by null.
    private static bool IsWrittenWhole(KnownWritings known, JsonPropertyInfo member) =>
        new NullFallback<Func<object, object?>, bool>(member.Get, _ => true, () => false)
            .Value()
            && !new object?[] { member.CustomConverter, member.ShouldSerialize }
                .OfType<object>()
                .Any()
            && member.PropertyType.IsSealed
            && IsSingleValue(
                Shape(
                    known,
                    WithoutNullable(member.PropertyType)
                )
            );

    /// <summary>Whether System.Text.Json writes the class as one value, such as a number.</summary>
    // A converter of an app may leave out what a caller can read, and its class alone tells it apart.
#pragma warning disable STRICT1022
    private static bool IsSingleValue(JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.None
            && shape.Converter.GetType().Assembly == typeof(JsonSerializer).Assembly;
#pragma warning restore STRICT1022

    /// <summary>Class without its Nullable, such as int for int?.</summary>
    // System.Text.Json writes such a value by the converter of its class, yet names a converter of its own.
    private static Type WithoutNullable(Type given) =>
        given.IsGenericType && given.GetGenericTypeDefinition() == typeof(Nullable<>)
            ? given.GetGenericArguments()[0]
            : given;

    /// <summary>Whether the object is of the SDK or derives from it.</summary>
    // Pairs and tuples are left out, for their members show all they hold.
    private static bool IsSdkObject(JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.Object
            && HasSdkPart(shape.Type)
            && !shape.Type.IsAssignableTo(typeof(ITuple))
            && shape.Type != typeof(DictionaryEntry)
            && !(shape.Type.IsGenericType && shape.Type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>));

    /// <summary>Whether the class or a base class is part of the SDK.</summary>
    // Every class derives from object, and every struct from ValueType, so these two are left out.
    // System.Type answers null for the base of object.
    private static bool HasSdkPart(Type given) =>
        given.BaseType is { } parent
            && given != typeof(ValueType)
            && (
                new IsFromSdk(given)
                    .Holds()
                    || HasSdkPart(parent)
            );

    /// <summary>Whether the collection has more than elements, such as the key of a group.</summary>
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
