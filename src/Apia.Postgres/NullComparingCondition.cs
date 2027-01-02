using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Postgres;

/// <summary>Condition that compares a missing value as C# does, where SQL leaves the entity out.</summary>
// Example: <c>booking.GuestId != me</c> becomes <c>booking.GuestId != me || booking.GuestId == null</c>. A negation moves
// down to the comparisons, because SQL answers neither a comparison with a missing value nor its negation.
public sealed class NullComparingCondition<T>(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
    () =>
        Expression.Lambda<Func<T, bool>>(
            Answering(condition.Body, true),
            condition.Parameters
        )
)
{
    private static Expression Answering(Expression piece, bool answer) =>
        piece switch
        {
            UnaryExpression { NodeType: ExpressionType.Not } negation => Answering(negation.Operand, !answer),
            BinaryExpression { NodeType: ExpressionType.AndAlso or ExpressionType.OrElse } joined =>
                Expression.MakeBinary(
                    joined.NodeType == ExpressionType.AndAlso == answer ? ExpressionType.AndAlso : ExpressionType.OrElse,
                    Answering(joined.Left, answer),
                    Answering(joined.Right, answer)
                ),
            BinaryExpression { NodeType: ExpressionType.Equal or ExpressionType.NotEqual } comparison =>
                comparison.NodeType == ExpressionType.Equal == answer
                    ? Equal(comparison.Left, comparison.Right)
                    : Unequal(comparison.Left, comparison.Right),
            BinaryExpression ordering when !answer =>
                MissingMembers(ordering.Left, ordering.Right)
                    .Aggregate<Expression, Expression>(
                        Expression.Not(ordering),
                        Expression.OrElse
                    ),
            MethodCallExpression { Method.Name: "Contains", Object: ConstantExpression values } search =>
                Contained(search, values, answer),
            MethodCallExpression { Method.Name: "Contains", Arguments: [ConstantExpression values, _] } search =>
                Contained(search, values, answer),
            _ => answer ? piece : Expression.Not(piece)
        };

    private static Expression Equal(Expression left, Expression right) =>
        MissingMembers(left, right) is [var leftMissing, var rightMissing]
            ? Expression.OrElse(
                Expression.Equal(left, right),
                Expression.AndAlso(leftMissing, rightMissing)
            )
            : Expression.Equal(left, right);

    private static Expression Unequal(Expression left, Expression right) =>
        MissingMembers(left, right) switch
        {
            [var leftMissing, var rightMissing] =>
                Expression.OrElse(
                    Expression.NotEqual(left, right),
                    Expression.OrElse(
                        Expression.AndAlso(
                            leftMissing,
                            Present(right)
                        ),
                        Expression.AndAlso(
                            Present(left),
                            rightMissing
                        )
                    )
                ),
            [var missing] when !IsNull(left) && !IsNull(right) =>
                Expression.OrElse(
                    Expression.NotEqual(left, right),
                    missing
                ),
            _ => Expression.NotEqual(left, right)
        };

    private static Expression Contained(MethodCallExpression search, ConstantExpression values, bool answer) =>
        MissingMembers(search.Arguments[^1]) is [var missing]
            ? HoldsNull(values, search.Arguments[^1].Type)
                ? ContainedOrMissing(search, values, missing, answer)
                : ContainedAndPresent(search, missing, answer)
            : answer
                ? search
                : Expression.Not(search);

    private static Expression ContainedAndPresent(MethodCallExpression search, Expression missing, bool answer) =>
        answer
            ? search
            : Expression.OrElse(
                Expression.Not(search),
                missing
            );

    private static Expression ContainedOrMissing(
        MethodCallExpression search, ConstantExpression values, Expression missing, bool answer
    ) =>
        answer
            ? Expression.OrElse(search, missing)
            : Expression.AndAlso(
                Expression.Not(SearchWithoutNull(values, search.Arguments[^1])),
                Present(search.Arguments[^1])
            );

    private static MethodCallExpression SearchWithoutNull(ConstantExpression values, Expression searched) =>
        Expression.Call(
            typeof(Enumerable),
            nameof(Enumerable.Contains),
            [searched.Type],
            Expression.Constant(
                Evaluated<object>(
                    Expression.Call(
                        typeof(Enumerable),
                        nameof(Enumerable.ToArray),
                        [searched.Type],
                        OverItems(nameof(Enumerable.Where), values, searched.Type, Expression.NotEqual)
                    )
                )
            ),
            searched
        );

    private static bool HoldsNull(ConstantExpression values, Type item) =>
        Evaluated<bool>(OverItems(nameof(Enumerable.Any), values, item, Expression.Equal));

    private static MethodCallExpression OverItems(
        string method, ConstantExpression values, Type item, Func<Expression, Expression, Expression> comparedWithNull
    )
    {
        var parameter = Expression.Parameter(item);
        return Expression.Call(
            typeof(Enumerable),
            method,
            [item],
            values,
            Expression.Lambda(
                comparedWithNull(
                    parameter,
                    Expression.Constant(null, item)
                ),
                parameter
            )
        );
    }

    private static TResult Evaluated<TResult>(Expression piece) =>
        Expression.Lambda<Func<TResult>>(piece)
            .Compile(preferInterpretation: true)();

    private static Expression[] MissingMembers(params Expression[] operands) =>
        operands.Select(Unconverted)
            .OfType<MemberExpression>()
            .Where(member => !member.Type.IsValueType || IsNullable(member.Type))
            .Select(member =>
                Expression.Equal(
                    member,
                    Expression.Constant(null, member.Type)
                )
            ).ToArray<Expression>();

    private static BinaryExpression Present(Expression operand)
    {
        var member = Unconverted(operand);
        return Expression.NotEqual(
            member,
            Expression.Constant(null, member.Type)
        );
    }

    private static bool IsNullable(Type member) =>
        member.IsGenericType && member.GetGenericTypeDefinition() == typeof(Nullable<>);

    private static Expression Unconverted(Expression operand) =>
        operand is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } conversion
            ? Unconverted(conversion.Operand)
            : operand;

    private static bool IsNull(Expression operand) => operand is ConstantExpression { Value: null };
}
