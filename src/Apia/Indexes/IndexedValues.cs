using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using Apia.Memory.Store;

namespace Apia.Indexes;

/// <summary>
/// The values the given conditions ask of an index's first member by == or Contains; a part under || or ! asks none.
/// </summary>
public sealed class IndexedValues<T>(IReadOnlyList<EntityIndex<T>> indexes, IEnumerable<Expression<Func<T, bool>>> conditions)
    : ReadOnlyCollectionEnvelope<MemberValues>(() =>
        conditions.SelectMany(condition =>
            Asked(
                condition.Body,
                indexes.Select(index => index.Members[0])
                    .ToHashSet()
            )
        ).ToList()
    )
{
    /// <summary>The values each part of the condition joined by &amp;&amp; asks one of the members for.</summary>
    private static IEnumerable<MemberValues> Asked(Expression condition, IReadOnlySet<MemberInfo> members) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        condition switch
        {
            BinaryExpression { NodeType: ExpressionType.AndAlso } both => Asked(both.Left, members)
                .Concat(
                    Asked(both.Right, members)
                ),
            BinaryExpression { NodeType: ExpressionType.Equal, Left: ConstantExpression value } equality =>
                Asked(equality.Right, new[] { value.Value }, members),
            BinaryExpression { NodeType: ExpressionType.Equal, Right: ConstantExpression value } equality =>
                Asked(equality.Left, new[] { value.Value }, members),
            MethodCallExpression { Method.Name: "Contains", Method.IsStatic: false, Object: ConstantExpression { Value: IEnumerable values }, Arguments: [var member] } =>
                Asked(member, values, members),
            MethodCallExpression { Method.Name: "Contains", Method.IsStatic: true, Arguments: [ConstantExpression { Value: IEnumerable values }, var member] } =>
                Asked(member, values, members),
            _ => []
        };
#pragma warning restore STRICT1022

    /// <summary>The values asked of the member, where it is indexed and compares by Equals; none otherwise.</summary>
    private static IEnumerable<MemberValues> Asked(Expression member, IEnumerable values, IReadOnlySet<MemberInfo> members) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        member is MemberExpression { Expression: ParameterExpression } own && members.Contains(own.Member) && IsPlainValue(own.Type) && AreOwnValues(values, own.Type)
            ? [
                new MemberValues(
                    own.Member,
                    values.Cast<object>()
                        .ToList()
                )
            ]
            : [];
#pragma warning restore STRICT1022

    /// <summary>
    /// Whether the values are an array or a list, whose Contains compares by Equals, each a value the given kind holds.
    /// </summary>
    private static bool AreOwnValues(IEnumerable values, Type kind) =>
        // The values come as objects, so their class alone tells what they are.
#pragma warning disable STRICT1022
        (values is Array || IsList(values.GetType()))
            && values.Cast<object>()
                .All(value => value is { } present && present.GetType() == Underlying(kind));
#pragma warning restore STRICT1022

    /// <summary>Whether the kind is a list.</summary>
    private static bool IsList(Type kind) => kind.IsGenericType && kind.GetGenericTypeDefinition() == typeof(List<>);

    /// <summary>Whether values of the kind equal by Equals exactly where they equal by ==.</summary>
    private static bool IsPlainValue(Type given) =>
        Underlying(given)
            .IsPrimitive
            || Underlying(given)
                .IsEnum
            || new[]
            {
                typeof(string), typeof(Guid), typeof(decimal), typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan),
                typeof(DateOnly), typeof(TimeOnly)
            }.Contains(
                Underlying(given)
            );

    /// <summary>The kind a nullable one holds, or the kind itself.</summary>
    private static Type Underlying(Type given) =>
        Underlying(
            given,
            Nullable.GetUnderlyingType(given)
        );

    /// <summary>The kind that a nullable holds, or the given kind where it is no nullable.</summary>
    private static Type Underlying(Type given, Type? heldKind) =>
        // Nullable.GetUnderlyingType answers null for a kind that is no nullable.
#pragma warning disable STRICT1016
        heldKind == null ? given : heldKind;
#pragma warning restore STRICT1016
}
