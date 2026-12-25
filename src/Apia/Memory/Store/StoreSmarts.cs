
namespace Apia.Memory.Store;

/// <summary>Fluent composition of <see cref="IChangeStagingStores{TChangeSet}"/>.</summary>
public static class StoreSmarts
{
    /// <summary>These change staging stores and a store for one more entity.</summary>
    public static IChangeStagingStores<TChangeSet> With<TChangeSet, T>(
        this IChangeStagingStores<TChangeSet> stores,
        Func<TChangeSet, IStore<T>> changeSetAsStore
    ) =>
        new ChangeStagingStoresWith<TChangeSet, T>(stores, changeSetAsStore);
}
