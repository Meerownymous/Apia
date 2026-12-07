using Apia.Memory.Store;

namespace Apia.Composition;

/// <summary>Fluent composition of <see cref="IStoresIn{TTransaction}"/> out of <see cref="StoresWith{TTransaction, TEntity}"/>.</summary>
public static class StoreSmarts
{
    /// <summary>
    /// These stores, extended by a specialised store of type T, made in each transaction of the memory.
    /// The store writes through the transaction it is given and nowhere else, so it commits in the memory's
    /// one transaction.
    /// </summary>
    public static IStoresIn<TTransaction> With<TTransaction, T>(
        this IStoresIn<TTransaction> stores,
        Func<TTransaction, IStore<T>> store
    )
        => new StoresWith<TTransaction, T>(stores, store);
}
