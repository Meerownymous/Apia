using Apia.Memory;
using Timelines.Backend;

namespace Timelines.Tests.Backend;

/// <summary>The timelines in Postgres at the given connection, each memory in a schema of its own.</summary>
public sealed class FreshPostgresMemories(string connection)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            new PostgresTimelineMemory(connection, $"timelines_{Guid.NewGuid():N}")
        )
    );
