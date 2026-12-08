using Apia.Memory.Store;

namespace Apia.Composition;

/// <summary>Fluent composition of <see cref="IStoresPerCommit{TCommit}"/> out of <see cref="StoresWith{TCommit, TEntity}"/>.</summary>
public static class StoreSmarts
{
    /// <summary>
    /// These stores, extended by a specialised store of type T, made for each commit of the memory.
    /// The store writes through what its commit hands it and nowhere else, so it lands in the memory's one commit.
    /// </summary>
    public static IStoresPerCommit<TCommit> With<TCommit, T>(
        this IStoresPerCommit<TCommit> stores,
        Func<TCommit, IStore<T>> store
    ) =>
        new StoresWith<TCommit, T>(stores, store);
}
