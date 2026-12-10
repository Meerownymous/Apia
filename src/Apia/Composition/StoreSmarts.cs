using Apia.Memory.Store;

namespace Apia.Composition;

/// <summary>Fluent composition of <see cref="ITargetedStores{TTarget}"/> out of <see cref="TargetedStoresWith{TTarget, TEntity}"/>.</summary>
public static class StoreSmarts
{
    /// <summary>These stores, extended by a store of one more entity type, made for each target.</summary>
    public static ITargetedStores<TTarget> With<TTarget, T>(
        this ITargetedStores<TTarget> stores,
        Func<TTarget, IStore<T>> store
    ) =>
        new TargetedStoresWith<TTarget, T>(stores, store);
}
