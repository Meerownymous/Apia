using System.Collections;
using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Postgres;

/// <summary>The given condition, where a collection that contains an enum member is written as comparisons.</summary>
// Example: <c>states.Contains(order.State)</c> becomes <c>order.State == Open || order.State == Paid</c>.
public sealed class EnumComparingCondition<T>(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
    () =>
        Expression.Lambda<Func<T, bool>>(
            Compared(condition.Body),
            condition.Parameters
        )
)
{
    /// <summary>This part of the condition, with each such Contains written as comparisons.</summary>
    private static Expression Compared(Expression piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece switch
        {
            UnaryExpression unary => unary.Update(
                Compared(unary.Operand)
            ),
            BinaryExpression binary => binary.Update(
                Compared(binary.Left),
                binary.Conversion,
                Compared(binary.Right)
            ),
            MethodCallExpression
            {
                Method.Name: "Contains",
                Object: ConstantExpression { Value: IEnumerable values },
                Arguments: [.., MemberExpression { Type.IsEnum: true } member]
            } => Comparisons(member, values),
            MethodCallExpression
            {
                Method: { Name: "Contains", IsStatic: true },
                Arguments: [ConstantExpression { Value: IEnumerable values }, .., MemberExpression { Type.IsEnum: true } member]
            } => Comparisons(member, values),
            _ => piece
        };
#pragma warning restore STRICT1022

    /// <summary>Whether the member equals one of the values, which is false if there are none.</summary>
    private static Expression Comparisons(MemberExpression member, IEnumerable values) =>
        values.Cast<object>()
            .Select(value => Comparison(member, value))
            .DefaultIfEmpty(
                Expression.Constant(false)
            ).Aggregate(Expression.OrElse);

    /// <summary>Whether the member equals the value, compared as numbers, as the C# compiler does it.</summary>
    private static Expression Comparison(MemberExpression member, object value) =>
        Expression.Equal(
            Expression.Convert(member, typeof(int)),
            Expression.Constant(
                Convert.ToInt32(value)
            )
        );
}
