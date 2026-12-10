namespace Apia.Memory.Store;

/// <summary>Stores that answer as the ones given.</summary>
public abstract class StoresEnvelope(IStores inner) : IStores
{
    public IStore<T> Store<T>() => inner.Store<T>();
}
