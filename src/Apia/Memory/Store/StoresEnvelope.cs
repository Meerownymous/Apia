namespace Apia.Memory.Store;

/// <summary>Answers as the given <see cref="IStores"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class StoresEnvelope(IStores inner) : IStores
{
    public IStore<T> Store<T>() => inner.Store<T>();
}
