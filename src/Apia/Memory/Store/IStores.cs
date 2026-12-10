namespace Apia.Memory.Store;

/// <summary>Stores, one for each entity type.</summary>
public interface IStores
{
    /// <summary>The store holding entities of type T.</summary>
    IStore<T> Store<T>();
}
