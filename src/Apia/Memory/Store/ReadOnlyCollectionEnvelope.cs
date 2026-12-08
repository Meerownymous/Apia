using System.Collections;

namespace Apia.Memory.Store;

/// <summary>
/// Envelope for ReadOnlyCollection
/// </summary>
public abstract class ReadOnlyCollectionEnvelope<T> : IReadOnlyCollection<T>
{
    private readonly Lazy<IReadOnlyCollection<T>> inner;

    /// <summary>The collection that answers as the one given.</summary>
    public ReadOnlyCollectionEnvelope(IReadOnlyCollection<T> inner) : this(() => inner) { }

    /// <summary>The collection that answers as the one the given function makes, once, when it is first asked.</summary>
    public ReadOnlyCollectionEnvelope(Func<IReadOnlyCollection<T>> inner) => this.inner = new Lazy<IReadOnlyCollection<T>>(inner);

    public int Count => inner.Value.Count;

    public IEnumerator<T> GetEnumerator() => inner.Value.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
