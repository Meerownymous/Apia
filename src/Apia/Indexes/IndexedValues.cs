using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using Apia.Memory.Store;
using Apia.Null;

namespace Apia.Indexes;

/// <summary>Values that conditions ask for by == or Contains on the first member of an index.</summary>
// Parts under || or ! are left out, for an entity can satisfy the condition without them.
public sealed class IndexedValues<T>(IReadOnlyList<EntityIndex<T>> indexes, IEnumerable<Expression<Func<T, bool>>> conditions)
    : ReadOnlyCollectionEnvelope<MemberValues>(() =>
        conditions.SelectMany(condition =>
            AskedValues(
                condition.Body,
                indexes.Select(index => index.Members[0])
                    .ToHashSet()
            )
        ).ToList()
    )
{
    private static IEnumerable<MemberValues> AskedValues(Expression condition, IReadOnlySet<MemberInfo> members) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        condition switch
        {
            BinaryExpression { NodeType: ExpressionType.AndAlso } both => AskedValues(both.Left, members)
                .Concat(
                    AskedValues(both.Right, members)
                ),
            BinaryExpression { NodeType: ExpressionType.Equal, Left: ConstantExpression value } equality =>
                ValuesAskedOfMember(equality.Right, new[] { value.Value }, members),
            BinaryExpression { NodeType: ExpressionType.Equal, Right: ConstantExpression value } equality =>
                ValuesAskedOfMember(equality.Left, new[] { value.Value }, members),
            MethodCallExpression { Method.Name: "Contains", Method.IsStatic: false, Object: ConstantExpression { Value: IEnumerable values }, Arguments: [var member] } =>
                ValuesAskedOfMember(member, values, members),
            MethodCallExpression { Method.Name: "Contains", Method.IsStatic: true, Arguments: [ConstantExpression { Value: IEnumerable values }, var member] } =>
                ValuesAskedOfMember(member, values, members),
            _ => []
        };
#pragma warning restore STRICT1022

    private static IEnumerable<MemberValues> ValuesAskedOfMember(Expression member, IEnumerable values, IReadOnlySet<MemberInfo> members) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        member is MemberExpression { Expression: ParameterExpression } own && members.Contains(own.Member) && ComparesLikeEquals(own.Type)
            && AreListedValuesOf(
                values,
                WithoutNullable(own.Type)
            )
            ? [
                new MemberValues(
                    own.Member,
                    values.Cast<object>()
                        .ToList()
                )
            ]
            : [];
#pragma warning restore STRICT1022

    private static bool AreListedValuesOf(IEnumerable values, Type kind) =>
        // The values come as objects, so their class alone tells what they are.
#pragma warning disable STRICT1022
        // Contains of an array or a list compares by Equals. A set may have its own comparer.
        (values is Array || IsList(values.GetType()))
            && values.Cast<object>()
                .All(value => value is { } present && present.GetType() == kind);
#pragma warning restore STRICT1022

    private static bool IsList(Type kind) => kind.IsGenericType && kind.GetGenericTypeDefinition() == typeof(List<>);

    private static bool ComparesLikeEquals(Type given) =>
        WithoutNullable(given)
            .IsPrimitive
            || WithoutNullable(given)
                .IsEnum
            || new[]
            {
                typeof(string), typeof(Guid), typeof(decimal), typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan),
                typeof(DateOnly), typeof(TimeOnly)
            }.Contains(
                WithoutNullable(given)
            );

    private static Type WithoutNullable(Type given) =>
        // Nullable.GetUnderlyingType answers null for a kind that is no nullable.
        new NullFallback<Type>(
            Nullable.GetUnderlyingType(given),
            () => given
        ).Value();
}
