using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given stores, each noting the ids of every read put to it.</summary>
public sealed class IdNotingStores(IStores inner, List<IReadOnlyCollection<Guid>> askedIds) : IStores
{
    public IStore<T> Store<T>() => new IdNotingStore<T>(inner.Store<T>(), askedIds);
}
