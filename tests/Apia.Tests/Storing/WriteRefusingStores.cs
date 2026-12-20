using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>Stores that hold nothing and throw on every write.</summary>
public sealed class WriteRefusingStores : IStores
{
    public IStore<T> Store<T>() => new WriteRefusingStore<T>();
}
