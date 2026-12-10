using Apia.Memory.Store;
using OneOf;

namespace Apia.Composition;

/// <summary>The given specialised stores, extended by the store of one further entity type, made for each commit it is asked for.</summary>
public sealed class StoresWith<TTarget, TEntity>(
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
