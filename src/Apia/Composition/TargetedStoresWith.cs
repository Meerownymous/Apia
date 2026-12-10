using Apia.Memory.Store;
using OneOf;

namespace Apia.Composition;

/// <summary>The given stores, extended by the store of one more entity type, made for each target.</summary>
public sealed class TargetedStoresWith<TTarget, TEntity>(
    ITargetedStores<TTarget> inner,
    Func<TTarget, IStore<TEntity>> store
)
    : ITargetedStores<TTarget>
{
    public OneOf<IStore<T>, None> Store<T>(TTarget target) =>
        typeof(T) == typeof(TEntity)
            ? OneOf<IStore<T>, None>.FromT0(
                (IStore<T>)store(target)
            )
            : inner.Store<T>(target);
}
