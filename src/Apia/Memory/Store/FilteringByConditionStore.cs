using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Memory.Store;

/// <summary>
/// The given store, read by the parts of a condition in Apia's condition language, the others tested in the app over
/// what that read returns.
/// </summary>
public sealed class FilteringByConditionStore<T>(IStore<T> inner)
    : StoreEnvelope<T>(
        inner.Entity,
        inner.Versions,
        inner.All,
        conditions =>
            Filtered(
                inner,
                conditions,
                Parts(conditions)
                    .ToLookup(part =>
                        new IsInLanguage<T>(part)
                            .Holds()
                    )
            ),
        inner.Write
    )
{
    /// <summary>
    /// The entities that satisfy every condition: the parts in the language narrow the read, the others are tested in
    /// the app.
    /// </summary>
    private static IAsyncEnumerable<T> Filtered(
        IStore<T> inner,
        Expression<Func<T, bool>>[] conditions,
        ILookup<bool, Expression<Func<T, bool>>> partsByLanguage
    ) =>
        partsByLanguage[false].Any()
            ? Tested(
                partsByLanguage[true].Any()
                    ? inner.Matching(partsByLanguage[true].ToArray())
                    : inner.All(),
                partsByLanguage[false]
            )
            : inner.Matching(conditions);

    /// <summary>The entities that satisfy every one of the conditions, tested one by one.</summary>
    private static IAsyncEnumerable<T> Tested(
        IAsyncEnumerable<T> entities, IEnumerable<Expression<Func<T, bool>>> conditions
    )
    {
        var tests = conditions.Select(condition => condition.Compile())
            .ToArray();
        return entities.Where(entity => tests.All(test => test(entity)));
    }

    /// <summary>The conditions split at every &amp;&amp; that joins their whole bodies, each part a condition of its own.</summary>
    private static IEnumerable<Expression<Func<T, bool>>> Parts(
        Expression<Func<T, bool>>[] conditions
    ) =>
        conditions.SelectMany(condition =>
            PartBodies(condition.Body)
                .Select(part =>
                    part == condition.Body
                        ? condition
                        : Expression.Lambda<Func<T, bool>>(part, condition.Parameters)
                )
        );

    /// <summary>The parts of a body that an &amp;&amp; at its top joins, the body itself where none does.</summary>
    private static IEnumerable<Expression> PartBodies(Expression body) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        body is BinaryExpression { NodeType: ExpressionType.AndAlso } both
#pragma warning restore STRICT1022
            ? PartBodies(both.Left)
                .Concat(
                    PartBodies(both.Right)
                )
            : [body];
}
