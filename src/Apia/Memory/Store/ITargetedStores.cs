using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores, each made for the target it writes into.</summary>
/// <typeparam name="TTarget">What a store stages its writes in.</typeparam>
public interface ITargetedStores<in TTarget>
{
    /// <summary>
    /// The store of one entity, writing into the given target and nowhere else, or <see cref="None"/> where there is none
    /// for it.
    /// </summary>
    OneOf<IStore<T>, None> Store<T>(TTarget target);
}
