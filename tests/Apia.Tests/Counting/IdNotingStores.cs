using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given stores, each noting the ids of every question it is asked.</summary>
public sealed class IdNotingStores(IStores inner, List<IReadOnlyCollection<Guid>> asked) : IStores
{
    public IStore<T> Store<T>() => new IdNotingStore<T>(inner.Store<T>(), asked);
}
