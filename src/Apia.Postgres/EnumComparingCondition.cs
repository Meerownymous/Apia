using System.Collections;
using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Postgres;

/// <summary>Condition that compares an enum member with each value, instead of checking whether a collection contains it.</summary>
// Example: <c>states.Contains(order.State)</c> becomes <c>order.State == Open || order.State == Paid</c>.
public sealed class EnumComparingCondition<T>(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
    () =>
        Expression.Lambda<Func<T, bool>>(
            RewrittenEnumComparisons(condition.Body),
            condition.Parameters
        )
)
{
    private static Expression RewrittenEnumComparisons(Expression piece) =>
#pragma warning disable SNIP1022_ClassQuestion
        piece switch
        {
            UnaryExpression unary => unary.Update(
                RewrittenEnumComparisons(unary.Operand)
            ),
            BinaryExpression binary => binary.Update(
                RewrittenEnumComparisons(binary.Left),
                binary.Conversion,
                RewrittenEnumComparisons(binary.Right)
            ),
            MethodCallExpression
            {
                Method.Name: "Contains",
                Object: ConstantExpression { Value: IEnumerable values },
                Arguments: [.., MemberExpression { Type.IsEnum: true } member]
            } => EqualsAnyValue(member, values),
            MethodCallExpression
            {
                Method: { Name: "Contains", IsStatic: true },
                Arguments: [ConstantExpression { Value: IEnumerable values }, .., MemberExpression { Type.IsEnum: true } member]
            } => EqualsAnyValue(member, values),
            _ => piece
        };
#pragma warning restore SNIP1022_ClassQuestion

    private static Expression EqualsAnyValue(MemberExpression member, IEnumerable values) =>
        values.Cast<object>()
            .Select(value => EqualsAsNumber(member, value))
            .DefaultIfEmpty(
                Expression.Constant(false)
            ).Aggregate(Expression.OrElse);

    private static Expression EqualsAsNumber(MemberExpression member, object value) =>
        Expression.Equal(
            Expression.Convert(member, typeof(int)),
            Expression.Constant(
                Convert.ToInt32(value)
            )
        );
}
