using OneOf;

namespace Apia.Memory.Store;

/// <summary>Specialised stores that answer as the one given; a class that is a composition of it wears this envelope.</summary>
public abstract class StoresPerCommitEnvelope<TCommit> : IStoresPerCommit<TCommit>
{
    private readonly IStoresPerCommit<TCommit> inner;

    /// <summary>The specialised stores that answer as the one given.</summary>
    public StoresPerCommitEnvelope(IStoresPerCommit<TCommit> inner) => this.inner = inner;

    public OneOf<IStore<T>, None> Store<T>(TCommit commit) => inner.Store<T>(commit);
}
