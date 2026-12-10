using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores that hold nothing.</summary>
public sealed class EmptyTargetedStores<TTarget> : ITargetedStores<TTarget>
{
    public OneOf<IStore<T>, None> Store<T>(TTarget target) => new None(typeof(T));
}
