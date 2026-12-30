using System.Collections;

namespace Apia.Memory.Store;

/// <summary>Collection, made by the function on first use.</summary>
public abstract class ReadOnlyCollectionEnvelope<T>(Func<IReadOnlyCollection<T>> inner) : IReadOnlyCollection<T>
{
    private readonly Lazy<IReadOnlyCollection<T>> inner = new(inner);

    /// <summary>Collection that behaves like the given one.</summary>
    public ReadOnlyCollectionEnvelope(IReadOnlyCollection<T> inner) : this(() => inner) { }

    public int Count => inner.Value.Count;

    public IEnumerator<T> GetEnumerator() => inner.Value.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
