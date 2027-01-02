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
using Replycate;

namespace Apia.Memory.Branch.Questions;

/// <summary>Bytes of the values that a caller can read in a result.</summary>
// A result that may hide a value gives different bytes on each call, so it never equals another result.
public sealed class ReadableValueBytes : IResultBytes
{
    private readonly KnownWriters known = new(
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

    private static JsonTypeInfo MembersAndKind(KnownWriters known, Type given)
    {
        JsonTypeInfo shape;
        try
        {
            shape = known.JsonOptions.Value.GetTypeInfo(given);
        }
        catch (InvalidOperationException)
        {
            shape = known.NothingRequiringOptions.Value.GetTypeInfo(given);
        }
        return shape;
    }

    private static void WriteValue<T>(KnownWriters known, ResultJson target, T value)
    {
        if (value is { } present)
            known.ByClass.GetOrAdd(
#pragma warning disable SNIP1022_ClassQuestion
                present.GetType(),
#pragma warning restore SNIP1022_ClassQuestion
                static (given, all) => WriterOfClass(all, given),
                known
            )(target, present);
        else
            target.Writer.WriteNullValue();
    }

    private static Action<ResultJson, object> WriterOfClass(KnownWriters known, Type given) =>
        new DefinesEquality(given)
            .Holds()
                ? SharedIdWriter(given)
                : given.IsAssignableTo(typeof(IOneOf))
                    ? UnionWriter(known, given)
                    : given.IsAssignableTo(typeof(IRefusal))
                        ? NamedWriter(
                            given,
#pragma warning disable SNIP1021_Cast
                            (target, value) => WriteValue(known, target, ((IRefusal)value).Content())
#pragma warning restore SNIP1021_Cast
                        )
                        : ShapeWriter(
                            known,
                            MembersAndKind(known, given)
                        );

    private static Action<ResultJson, object> UnionWriter(KnownWriters known, Type given) =>
        new HidesState(given, [])
            .Holds()
                ? FreshWriter()
                : NamedWriter(
                    given,
#pragma warning disable SNIP1021_Cast
                    (target, value) => WriteUnion(known, target, (IOneOf)value)
#pragma warning restore SNIP1021_Cast
                );

    private static Action<ResultJson, object> ShapeWriter(KnownWriters known, JsonTypeInfo shape)
    {
        var members = shape.Properties
            .SelectMany(member => ReadableMembers(known, shape.Type, member))
            .ToList();
        var hidesState = new HidesState(
            shape.Type,
            members.Select(member => member.Source)
        );
        return IsSdkObject(shape)
            ? SdkObjectWriter(shape.Type)
            : IsWrittenWhole(known, shape, hidesState)
                ? NamedWriter(
                    shape.Type,
                    (target, value) => JsonSerializer.Serialize(target.Writer, value, shape)
                )
                : shape.Kind == JsonTypeInfoKind.None
                    || (shape.Kind == JsonTypeInfoKind.Object ? members.Count == 0 : HoldsMoreThanElements(shape.Type))
                    || hidesState.Holds()
                    ? FreshWriter()
                    : shape.Kind == JsonTypeInfoKind.Object
                        ? NamedWriter(
                            shape.Type,
                            (target, value) => WriteMembers(target, value, members)
                        )
#pragma warning disable SNIP1021_Cast
                        : ElementsWriter(
                            shape.Type,
                            (target, value) => WriteElements(known, target, (IEnumerable)value)
                        );
#pragma warning restore SNIP1021_Cast
    }

    private static Action<ResultJson, object> ElementsWriter(Type given, Action<ResultJson, object> inner) =>
        new IsWrittenByHand(given)
            .Holds()
                ? NamedWriter(given, inner)
                : inner;

    private static Action<ResultJson, object> SdkObjectWriter(Type given) =>
        new IsFromSdk(given)
            .Holds()
            && given.GetInterfaces()
                .Any(shape =>
                    shape.IsGenericType
                        && shape.GetGenericTypeDefinition() == typeof(IEquatable<>)
                        && shape.GetGenericArguments()[0] == given
                )
                ? SharedIdWriter(given)
                : FreshWriter();

    private static Action<ResultJson, object> NamedWriter(Type given, Action<ResultJson, object> inner)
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

    private static Action<ResultJson, object> SharedIdWriter(Type given) =>
        NamedWriter(
            given,
            (target, value) =>
                target.Writer.WriteStringValue(target.SharedId(given, value))
        );

    private static Action<ResultJson, object> FreshWriter() =>
        (target, _) =>
            target.Writer.WriteStringValue(Guid.NewGuid());

    private static void WriteUnion(KnownWriters known, ResultJson target, IOneOf union) =>
        WriteElements(known, target, new[] { union.Index, union.Value });

    private static void WriteMembers(
        ResultJson target, object value, IReadOnlyList<ReadableMember> members
    )
    {
        target.Writer.WriteStartObject();
        foreach (var member in members)
        {
            target.Writer.WritePropertyName(member.Source.Name);
            member.MemberWriter(target, value);
        }
        target.Writer.WriteEndObject();
    }

    private static void WriteElements(KnownWriters known, ResultJson target, IEnumerable elements)
    {
        target.Writer.WriteStartArray();
        foreach (var element in elements)
            WriteValue(known, target, element);
        target.Writer.WriteEndArray();
    }

#pragma warning disable SNIP1022_ClassQuestion
    private static IEnumerable<ReadableMember> ReadableMembers(KnownWriters known, Type holder, JsonPropertyInfo member) =>
        member.AttributeProvider is MemberInfo source
            && (member.Get is { } || source is FieldInfo or PropertyInfo { GetMethod.IsPublic: true })
            ? [
                new ReadableMember(
                    source,
                    member.Get is { } read
                        ? ValueWriter(known, read)
                        : IgnoredWriter(known, holder, source)
                )
            ]
            : [];
#pragma warning restore SNIP1022_ClassQuestion

    private static Action<ResultJson, object> IgnoredWriter(KnownWriters known, Type holder, MemberInfo source)
    {
        var value = Expression.Parameter(
            typeof(object),
            "value"
        );
        return ValueWriter(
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

    private static Action<ResultJson, object> ValueWriter<T>(KnownWriters known, Func<object, T> holderAsValue) =>
        (target, holder) =>
            WriteValue(
                known,
                target,
                holderAsValue(holder)
            );

    private static bool IsWrittenWhole(KnownWriters known, JsonTypeInfo shape, IFact hidesState) =>
        IsSingleValue(shape)
            || shape.Kind == JsonTypeInfoKind.Object
                && shape.Properties.Count > 0
                && shape.Properties.All(member => IsMemberWrittenWhole(known, member))
                && !hidesState.Holds();

    private static bool IsMemberWrittenWhole(KnownWriters known, JsonPropertyInfo member) =>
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

#pragma warning disable SNIP1022_ClassQuestion
    private static bool IsSingleValue(JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.None
            && shape.Converter.GetType().Assembly == typeof(JsonSerializer).Assembly;
#pragma warning restore SNIP1022_ClassQuestion

    private static Type WithoutNullable(Type given) =>
        given.IsGenericType && given.GetGenericTypeDefinition() == typeof(Nullable<>)
            ? given.GetGenericArguments()[0]
            : given;

    private static bool IsSdkObject(JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.Object
            && HasSdkPart(shape.Type)
            && !shape.Type.IsAssignableTo(typeof(ITuple))
            && shape.Type != typeof(DictionaryEntry)
            && !(shape.Type.IsGenericType && shape.Type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>));

    private static bool HasSdkPart(Type given) =>
        given.BaseType is { } parent
            && given != typeof(ValueType)
            && (
                new IsFromSdk(given)
                    .Holds()
                    || HasSdkPart(parent)
            );

    private static bool HoldsMoreThanElements(Type given) =>
        given.IsAssignableTo(typeof(NameObjectCollectionBase))
            || !given.IsAssignableTo(typeof(ICollection))
                && !given
                    .GetInterfaces()
                    .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            || given
                .GetInterfaces()
                .Any(shape => shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(IGrouping<,>));

    /// <summary>Member that a caller can read, and how to write it.</summary>
    private sealed record ReadableMember(MemberInfo Source, Action<ResultJson, object> MemberWriter);

    /// <summary>JSON of one result while it is being written.</summary>
    // Equal values of a class share the same id.
    private sealed record ResultJson(Utf8JsonWriter Writer, Func<Type, object, Guid> SharedId);

    /// <summary>How to write each class seen so far.</summary>
    private sealed record KnownWriters(
        Lazy<JsonSerializerOptions> JsonOptions,
        Lazy<JsonSerializerOptions> NothingRequiringOptions,
        ConcurrentDictionary<Type, Action<ResultJson, object>> ByClass
    );
}
