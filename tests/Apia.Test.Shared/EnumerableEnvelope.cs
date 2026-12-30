using System.Collections;

namespace Apia.Test.Shared;

/// <summary>Enumerable that behaves like the given one.</summary>
public abstract class EnumerableEnvelope<T>(IEnumerable<T> inner) : IEnumerable<T>
{
    public IEnumerator<T> GetEnumerator() => inner.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
