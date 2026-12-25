using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using Apia.Memory.Store;

namespace Apia.Indexes;

/// <summary>The values that conditions ask for by == or Contains on the first member of an index.</summary>
// Parts under || or ! are left out, for an entity can satisfy the condition without them.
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
    /// <summary>The values that the parts of the condition joined by &amp;&amp; ask for.</summary>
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

    /// <summary>The values asked of the member, or none if an index cannot find them.</summary>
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

    /// <summary>Whether the values are an array or a list of values of the given kind.</summary>
    // The Contains of these two compares by Equals. That of a set may use a comparer of its own.
    private static bool AreOwnValues(IEnumerable values, Type kind) =>
        // The values come as objects, so their class alone tells what they are.
#pragma warning disable STRICT1022
        (values is Array || IsList(values.GetType()))
            && values.Cast<object>()
                .All(value => value is { } present && present.GetType() == Underlying(kind));
#pragma warning restore STRICT1022

    /// <summary>Whether the kind is a list.</summary>
    private static bool IsList(Type kind) => kind.IsGenericType && kind.GetGenericTypeDefinition() == typeof(List<>);

    /// <summary>Whether == and Equals agree for values of this kind.</summary>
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

    /// <summary>The kind itself, or the kind inside a nullable one, such as Guid for <c>Guid?</c>.</summary>
    private static Type Underlying(Type given) =>
        // Nullable.GetUnderlyingType answers null for a kind that is no nullable.
#pragma warning disable STRICT1016
        Nullable.GetUnderlyingType(given) switch
        {
            null => given,
            var held => held
        };
#pragma warning restore STRICT1016
}
