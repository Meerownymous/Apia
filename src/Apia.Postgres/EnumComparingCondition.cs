using System.Collections;
using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Postgres;

/// <summary>Condition that compares an enum member with each value, instead of asking a collection for it.</summary>
// Example: <c>states.Contains(order.State)</c> becomes <c>order.State == Open || order.State == Paid</c>.
public sealed class EnumComparingCondition<T>(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
    () =>
        Expression.Lambda<Func<T, bool>>(
            WithEnumsCompared(condition.Body),
            condition.Parameters
        )
)
{
    private static Expression WithEnumsCompared(Expression piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece switch
        {
            UnaryExpression unary => unary.Update(
                WithEnumsCompared(unary.Operand)
            ),
            BinaryExpression binary => binary.Update(
                WithEnumsCompared(binary.Left),
                binary.Conversion,
                WithEnumsCompared(binary.Right)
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
#pragma warning restore STRICT1022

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
