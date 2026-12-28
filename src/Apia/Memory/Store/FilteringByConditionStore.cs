using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Memory.Store;

/// <summary>Store that also takes conditions outside Apia's condition language.</summary>
public sealed class FilteringByConditionStore<T>(IStore<T> inner)
    : StoreEnvelope<T>(
        inner.Entity,
        inner.Versions,
        inner.All,
        conditions =>
            FilteredByConditions(
                inner,
                conditions,
                ConditionsSplitAtAnd(conditions)
                    .ToLookup(part =>
                        new IsInLanguage<T>(part)
                            .Holds()
                    )
            ),
        inner.Write
    )
{
    private static IAsyncEnumerable<T> FilteredByConditions(
        IStore<T> inner,
        Expression<Func<T, bool>>[] conditions,
        ILookup<bool, Expression<Func<T, bool>>> partsByLanguage
    ) =>
        // The parts in the language narrow the read, the app tests the others.
        partsByLanguage[false].Any()
            ? FilteredInApp(
                partsByLanguage[true].Any()
                    ? inner.Matching(partsByLanguage[true].ToArray())
                    : inner.All(),
                partsByLanguage[false]
            )
            : inner.Matching(conditions);

    private static IAsyncEnumerable<T> FilteredInApp(
        IAsyncEnumerable<T> entities, IEnumerable<Expression<Func<T, bool>>> conditions
    )
    {
        var tests = conditions.Select(condition => condition.Compile())
            .ToArray();
        return entities.Where(entity => tests.All(test => test(entity)));
    }

    private static IEnumerable<Expression<Func<T, bool>>> ConditionsSplitAtAnd(
        Expression<Func<T, bool>>[] conditions
    ) =>
        conditions.SelectMany(condition =>
            PartsSplitAtAnd(condition.Body)
                .Select(part =>
                    part == condition.Body
                        ? condition
                        : Expression.Lambda<Func<T, bool>>(part, condition.Parameters)
                )
        );

    private static IEnumerable<Expression> PartsSplitAtAnd(Expression body) =>
        body is BinaryExpression { NodeType: ExpressionType.AndAlso } both
            ? PartsSplitAtAnd(both.Left)
                .Concat(
                    PartsSplitAtAnd(both.Right)
                )
            : [body];
}
