using Apia.Identity;
using Apia.Memory;
using Apia.Postgres;

namespace Apia.Tests.Backend;

/// <summary>
/// The Postgres backend at the given connection composed from identities alone, each memory in a schema and a
/// small pool of its own.
/// </summary>
public sealed class IdentifiedPostgresMemories(string connection) : IIdentifiedMemories
{
    public IMemory Memory(params IIdentities[] identities)
        => new PostgresMemory(
            $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            identities
        );
}
