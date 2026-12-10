using OneOf;

namespace Apia.Memory.Store;

/// <summary>Specialised stores that answer as the one given; a class that is a composition of it wears this envelope.</summary>
public abstract class TargetedStoresEnvelope<TTarget> : ITargetedStores<TTarget>
{
    private readonly ITargetedStores<TTarget> inner;

    /// <summary>The specialised stores that answer as the one given.</summary>
    public TargetedStoresEnvelope(ITargetedStores<TTarget> inner) => this.inner = inner;

    public OneOf<IStore<T>, None> Store<T>(TTarget target) => inner.Store<T>(target);
}
