namespace Apia.Tests.Counting;

/// <summary>The stores of one backend, each writing the questions it is asked into the given list.</summary>
public sealed class RecordedStores(IStores inner, List<IReadOnlyCollection<Guid>> asked) : IStores
{
    public IEntityStore<T> Store<T>() where T : notnull => new RecordedEntityStore<T>(inner.Store<T>(), asked);
}
