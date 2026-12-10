using OneOf;

namespace Apia.Memory.Store;

/// <summary>The given stores, extended by the store of one more entity, made for each target.</summary>
public sealed class TargetedStoresWith<TTarget, TEntity>(
    ITargetedStores<TTarget> inner,
    Func<TTarget, IStore<TEntity>> targetAsStore
)
    : ITargetedStores<TTarget>
{
    public OneOf<IStore<T>, None> Store<T>(TTarget target) =>
        typeof(T) == typeof(TEntity)
            ? OneOf<IStore<T>, None>.FromT0(
                (IStore<T>)targetAsStore(target)
            )
            : inner.Store<T>(target);
}
