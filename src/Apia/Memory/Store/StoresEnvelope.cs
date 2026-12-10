namespace Apia.Memory.Store;

/// <summary>Answers as the given <see cref="IStores"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class StoresEnvelope : IStores
{
    private readonly IStores inner;

    /// <summary>Answers as the one given.</summary>
    public StoresEnvelope(IStores inner) => this.inner = inner;

    public IStore<T> Store<T>() => inner.Store<T>();
}
