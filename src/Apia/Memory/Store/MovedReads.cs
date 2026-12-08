using System.Collections;

namespace Apia.Memory.Store;

/// <summary>
/// The ids of the given reads that the given stored versions contradict, each once: an id found whose version
/// moved or that is gone, and an id found absent that has arrived since.
/// </summary>
public sealed class MovedReads(Reads reads, IReadOnlyDictionary<Guid, Guid> stored) : IEnumerable<Guid>
{
    public IEnumerator<Guid> GetEnumerator() =>
        reads.Found
            .Where(read => !stored.TryGetValue(read.Key, out var version) || version != read.Value)
            .Select(read => read.Key)
            .Concat(
                reads.Absent.Where(stored.ContainsKey)
            )
            .Distinct()
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
