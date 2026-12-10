using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given stores, each recording the questions it is asked in the given list.</summary>
public sealed class RecordedStores(IStores inner, List<IReadOnlyCollection<Guid>> asked) : IStores
{
    public IStore<T> Store<T>() => new RecordedStore<T>(inner.Store<T>(), asked);
}
