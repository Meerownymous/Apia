namespace Apia.Memory.Store;

/// <summary>Stores, one for each entity.</summary>
public interface IStores
{
    /// <summary>The store of one entity.</summary>
    IStore<T> Store<T>();
}
