using System.Linq.Expressions;
using Apia.Kinds;
using Apia.Memory.Entities;

namespace Apia.Memory.Store;

/// <summary>
/// The given stores, whose store of the entity reads by what the condition language holds of a condition and tests the
/// rest in the app.
/// </summary>
public sealed class FilteringByConditionStores<TEntity>(IStores inner) : IStores
{
    private readonly ComparedOwnKind<IStore<TEntity>> storeKind = new();
    private readonly Lazy<IStore<TEntity>> filteringStore = new(() =>
        new FilteringByConditionStore(
            inner.Store<TEntity>()
        )
    );

    public IStore<T> Store<T>() =>
        storeKind.Value(
            this,
            static stores => stores.filteringStore.Value,
            static stores => stores.Inner<T>()
        );

    /// <summary>The inner store of another entity.</summary>
    private IStore<T> Inner<T>() => inner.Store<T>();

    /// <summary>
    /// The given store, read by the parts of a condition in Apia's condition language, the others tested in the app over
    /// what that read returns.
    /// </summary>
    private sealed class FilteringByConditionStore(IStore<TEntity> inner)
        : StoreEnvelope<TEntity>(
            inner.Entity,
            inner.Versions,
            inner.All,
            conditions =>
                Filtered(
                    inner,
                    conditions,
                    Parts(conditions)
                        .ToLookup(part =>
                            new IsInLanguage<TEntity>(part)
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
        private static IAsyncEnumerable<TEntity> Filtered(
            IStore<TEntity> inner,
            Expression<Func<TEntity, bool>>[] conditions,
            ILookup<bool, Expression<Func<TEntity, bool>>> partsByLanguage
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
        private static IAsyncEnumerable<TEntity> Tested(
            IAsyncEnumerable<TEntity> entities, IEnumerable<Expression<Func<TEntity, bool>>> conditions
        )
        {
            var tests = conditions.Select(condition => condition.Compile())
                .ToArray();
            return entities.Where(entity => tests.All(test => test(entity)));
        }

        /// <summary>The conditions split at every &amp;&amp; that joins their whole bodies, each part a condition of its own.</summary>
        private static IEnumerable<Expression<Func<TEntity, bool>>> Parts(
            Expression<Func<TEntity, bool>>[] conditions
        ) =>
            conditions.SelectMany(condition =>
                PartBodies(condition.Body)
                    .Select(part =>
                        part == condition.Body
                            ? condition
                            : Expression.Lambda<Func<TEntity, bool>>(part, condition.Parameters)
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
}
