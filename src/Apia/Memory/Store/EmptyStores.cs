using OneOf;

namespace Apia.Memory.Store;

/// <summary>Specialised stores holding nothing yet, so every type keeps its backend's own store; the root a composition extends with <c>With</c>.</summary>
public sealed class EmptyStores<TTransaction> : IStoresIn<TTransaction>
{
    public OneOf<IStore<T>, None> Store<T>(TTransaction transaction) => new None();

    public bool Includes<T>() => false;
}
