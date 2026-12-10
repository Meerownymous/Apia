
namespace Apia.Memory.Store;

/// <summary>Fluent composition of <see cref="IChangeSetStores{TChangeSet}"/> out of <see cref="ChangeSetStoresWith{TChangeSet, TEntity}"/>.</summary>
public static class StoreSmarts
{
    /// <summary>These stores, extended by a store of one more entity, made for each change set.</summary>
    public static IChangeSetStores<TChangeSet> With<TChangeSet, T>(
        this IChangeSetStores<TChangeSet> stores,
        Func<TChangeSet, IStore<T>> changeSetAsStore
    ) =>
        new ChangeSetStoresWith<TChangeSet, T>(stores, changeSetAsStore);
}
