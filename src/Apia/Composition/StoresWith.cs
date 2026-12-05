using Apia.Memory.Store;
using OneOf;

namespace Apia.Composition;

/// <summary>The given specialised stores, extended by the store of one further entity type, made in each transaction it is asked in.</summary>
public sealed class StoresWith<TTransaction, TEntity>(
    IStoresIn<TTransaction> inner,
    Func<TTransaction, IStore<TEntity>> store)
    : IStoresIn<TTransaction>
{
    public OneOf<IStore<T>, None> Store<T>(TTransaction transaction)
        => typeof(T) == typeof(TEntity)
            ? OneOf<IStore<T>, None>.FromT0((IStore<T>)store(transaction))
            : inner.Store<T>(transaction);

    public bool Includes<T>() => typeof(T) == typeof(TEntity) || inner.Includes<T>();
}
