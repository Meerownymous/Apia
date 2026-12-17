using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given stores, each noting its entity at every read of all entities.</summary>
public sealed class AllReadNotingStores(IStores inner, List<Type> allReads) : IStores
{
    public IStore<T> Store<T>() => new AllReadNotingStore<T>(inner.Store<T>(), allReads);
}
