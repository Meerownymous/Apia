using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>Stores without entities that throw at every write.</summary>
public sealed class ReadOnlyStores : IStores
{
    public IStore<T> Store<T>() => new ReadOnlyStore<T>();
}
