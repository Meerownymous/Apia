using System.Collections;

namespace Apia.Memory.Store;

/// <summary>Ids whose stored version differs from the one read.</summary>
// Ids that were removed or added since the read also count.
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
