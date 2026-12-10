using OneOf;

namespace Apia.Memory.Store;

/// <summary>Stores, each made for the target it writes into.</summary>
/// <typeparam name="TTarget">What a store writes into, such as a session or a set of staged files.</typeparam>
public interface ITargetedStores<in TTarget>
{
    /// <summary>
    /// The store of type T, writing into the given target and nowhere else, or <see cref="None"/> where there is none
    /// for T.
    /// </summary>
    OneOf<IStore<T>, None> Store<T>(TTarget target);
}
