using System.Collections.Concurrent;

namespace Apia.Ram;

/// <summary>Query kinds kept in the process, in the given dictionary.</summary>
public sealed class RamQueryKinds(ConcurrentDictionary<string, byte> kinds)
    : QueryKindsEnvelope(
        kind => kinds.TryAdd(kind, 0),
        kind => kinds.TryRemove(kind, out _)
    )
{
    /// <summary>Query kinds that have noted none.</summary>
    public RamQueryKinds() : this(new ConcurrentDictionary<string, byte>()) { }
}
