using System.Linq.Expressions;
using Apia.Kinds;
using Apia.Memory.Entities;

namespace Apia.Memory.Store;

/// <summary>
/// The given stores, whose store of the entity reads only by conditions in Apia's condition language; any other throws,
/// naming the construct.
/// </summary>
public sealed class ConditionVerifyingStores<TEntity>(IStores inner) : IStores
{
    private readonly ComparedOwnKind<IStore<TEntity>> storeKind = new();
    private readonly Lazy<IStore<TEntity>> verifyingStore = new(() =>
        new ConditionVerifyingStore(
            inner.Store<TEntity>()
        )
    );

    public IStore<T> Store<T>() =>
        storeKind.Value(
            this,
            static stores => stores.verifyingStore.Value,
            static stores => stores.Inner<T>()
        );

    /// <summary>The inner store of another entity.</summary>
    private IStore<T> Inner<T>() => inner.Store<T>();

    /// <summary>
    /// The given store, read only by conditions in Apia's condition language; any other throws, naming the construct.
    /// </summary>
    private sealed class ConditionVerifyingStore(IStore<TEntity> inner)
        : StoreEnvelope<TEntity>(
            inner.Entity,
            inner.Versions,
            inner.All,
            conditions =>
                inner.Matching(
                    conditions.Select(Verified)
                        .ToArray()
                ),
            inner.Write
        )
    {
        /// <summary>The condition, where Apia's condition language holds it.</summary>
        private static Expression<Func<TEntity, bool>> Verified(Expression<Func<TEntity, bool>> condition) =>
            new LanguageHeldCondition<TEntity>(
                condition,
                construct => throw new InvalidOperationException(
                    $"A condition on {typeof(TEntity).Name} uses {construct}, which Apia's condition language " +
                    "does not hold. The language holds a member " +
                    "of the entity read, a value, comparisons of those joined by &&, || and !, the " +
                    "narrowing reads of a string, a containment test over a collection of values, and Any " +
                    "over a member array asking such a test of an item's Guid or string. " +
                    "Narrow by what the language holds and work the rest out over what the read returns, " +
                    $"allow unwarped filtering with new EntityBlueprint<{typeof(TEntity).Name}>(…)" +
                    ".AllowingUnwarpedFiltering(), or give the query a warp."
                )
            ).Statement();
    }
}
