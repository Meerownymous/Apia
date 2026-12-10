
namespace Apia.Memory.Store;

/// <summary>Fluent composition of <see cref="IChangeStagingStores{TChangeSet}"/> out of <see cref="ChangeStagingStoresWith{TChangeSet, TEntity}"/>.</summary>
public static class StoreSmarts
{
    /// <summary>These change staging stores, extended by a store of one more entity, made for each change set.</summary>
    public static IChangeStagingStores<TChangeSet> With<TChangeSet, T>(
        this IChangeStagingStores<TChangeSet> stores,
        Func<TChangeSet, IStore<T>> changeSetAsStore
    ) =>
        new ChangeStagingStoresWith<TChangeSet, T>(stores, changeSetAsStore);
}
