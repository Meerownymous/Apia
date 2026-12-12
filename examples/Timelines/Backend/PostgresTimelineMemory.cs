using Apia.Memory;
using Apia.Postgres;
using Npgsql;

namespace Timelines.Backend;

/// <summary>
/// The timelines and their images and videos kept in a Postgres schema, through a pool of twelve connections that let
/// go of an idle one after a second.
/// </summary>
public sealed class PostgresTimelineMemory(string connection, string schema) : MemoryEnvelope(() =>
    new PostgresMemory(
        Pooled(connection),
        schema,
        new TimelineBlueprint(
            new PostgresContents(
                Pooled(connection),
                schema
            )
        )
    )
)
{
    private const int POOL_SIZE = 12;

    /// <summary>The connection string with the pool of this memory.</summary>
    private static string Pooled(string connection) =>
        new NpgsqlConnectionStringBuilder(connection)
        {
            MaxPoolSize = POOL_SIZE,
            ConnectionIdleLifetime = 1,
            ConnectionPruningInterval = 1
        }.ConnectionString;
}
