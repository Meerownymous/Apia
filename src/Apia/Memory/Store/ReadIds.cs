using System.Collections;

namespace Apia.Memory.Store;

/// <summary>Every id the given reads name, found or absent, each once.</summary>
public sealed class ReadIds(Reads reads) : IReadOnlyCollection<Guid>
{
    private readonly HashSet<Guid> ids = [..reads.Found.Keys, ..reads.Absent];

    public int Count => ids.Count;

    public IEnumerator<Guid> GetEnumerator() => ids.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
