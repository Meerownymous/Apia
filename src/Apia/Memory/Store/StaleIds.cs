using System.Collections;

namespace Apia.Memory.Store;

/// <summary>The ids whose stored version differs from what was read.</summary>
// Ids that were removed or added since the read count too.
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
