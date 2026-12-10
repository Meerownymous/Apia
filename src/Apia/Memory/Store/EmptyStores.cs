using OneOf;

namespace Apia.Memory.Store;

/// <summary>Specialised stores holding nothing yet, so every type keeps its backend's own store; the root a composition extends with <c>With</c>.</summary>
public sealed class EmptyStores<TCommit> : IStoresPerCommit<TCommit>
{
    public OneOf<IStore<T>, None> Store<T>(TCommit commit) => new None(typeof(T));
}
