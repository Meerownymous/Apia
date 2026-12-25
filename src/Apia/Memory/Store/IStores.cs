namespace Apia.Memory.Store;

/// <summary>Stores, one for each kind of entity.</summary>
public interface IStores
{
    /// <summary>Store of one entity.</summary>
    IStore<T> Store<T>();
}
