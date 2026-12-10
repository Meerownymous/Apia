using OneOf;

namespace Apia.Memory.Store;

/// <summary>Targeted stores that answer as the ones given.</summary>
public abstract class TargetedStoresEnvelope<TTarget>(ITargetedStores<TTarget> inner) : ITargetedStores<TTarget>
{
    public OneOf<IStore<T>, None> Store<T>(TTarget target) => inner.Store<T>(target);
}
