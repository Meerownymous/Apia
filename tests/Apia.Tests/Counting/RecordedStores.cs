using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The stores of one backend, each writing the questions it is asked into the given list.</summary>
public sealed class RecordedStores(IStores inner, List<IReadOnlyCollection<Guid>> asked) : IStores
{
    public IStore<T> Store<T>() => new RecordedStore<T>(inner.Store<T>(), asked);
}
