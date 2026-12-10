using Apia.Memory.Store;

namespace Apia.Composition;

/// <summary>Fluent composition of <see cref="ITargetedStores{TTarget}"/> out of <see cref="StoresWith{TTarget, TEntity}"/>.</summary>
public static class StoreSmarts
{
    /// <summary>
    /// These stores, extended by a specialised store of type T, made for each commit of the memory.
    /// The store writes through what its commit hands it and nowhere else, so it lands in the memory's one commit.
    /// </summary>
    public static ITargetedStores<TTarget> With<TTarget, T>(
        this ITargetedStores<TTarget> stores,
        Func<TTarget, IStore<T>> store
    ) =>
        new StoresWith<TTarget, T>(stores, store);
}
