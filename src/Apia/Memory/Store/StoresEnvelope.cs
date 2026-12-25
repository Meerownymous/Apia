namespace Apia.Memory.Store;

/// <summary>Stores that behave as the given ones.</summary>
public abstract class StoresEnvelope(IStores inner) : IStores
{
    public IStore<T> Store<T>() => inner.Store<T>();
}
