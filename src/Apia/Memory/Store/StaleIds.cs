using System.Collections;

namespace Apia.Memory.Store;

/// <summary>
/// The ids of the given reads that the stored versions contradict: found ids that moved or are gone, absent ids that
/// arrived.
/// </summary>
public sealed class StaleIds(Reads reads, IReadOnlyDictionary<Guid, Guid> stored) : IEnumerable<Guid>
{
    public IEnumerator<Guid> GetEnumerator() =>
        reads.Found
            .Where(read => !stored.TryGetValue(read.Key, out var version) || version != read.Value)
            .Select(read => read.Key)
            .Concat(
                reads.Absent.Where(stored.ContainsKey)
            ).Distinct()
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
