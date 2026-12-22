using Apia.Kinds;
using Apia.Memory.Entities;

namespace Apia.Memory.Store;

/// <summary>
/// The given stores, whose store of the entity reads only by conditions in Apia's condition language; any other throws,
/// naming the construct.
/// </summary>
public sealed class ConditionVerifyingStores<TEntity>(IStores inner) : IStores
{
    private readonly Lazy<IStore<TEntity>> verifyingStore = new(() =>
        new ConditionVerifyingStore(
            inner.Store<TEntity>()
        )
    );

    public IStore<T> Store<T>()
    {
        var storeKind = new ComparedOwnKind<IStore<TEntity>>();
        return storeKind.IsOwn<IStore<T>>()
            ? storeKind.Own<IStore<T>>(verifyingStore.Value)
            : inner.Store<T>();
    }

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
                    conditions.Select(condition =>
                        new LanguageVerifyingCondition<TEntity>(condition)
                            .Statement()
                    ).ToArray()
                ),
            inner.Write
        );
}
