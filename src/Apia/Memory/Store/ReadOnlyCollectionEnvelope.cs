using System.Collections;

namespace Apia.Memory.Store;

/// <summary>
/// Envelope for ReadOnlyCollection
/// </summary>
public abstract class ReadOnlyCollectionEnvelope<T> : IReadOnlyCollection<T>
{
    private readonly IReadOnlyCollection<T> inner;

    /// <summary>The collection that answers as the one given.</summary>
    public ReadOnlyCollectionEnvelope(IReadOnlyCollection<T> inner) => this.inner = inner;

    public int Count => inner.Count;

    public IEnumerator<T> GetEnumerator() => inner.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
