using Apia.Memory;
using Npgsql;
using ResourcePlanning.Backend;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Departments in Postgres at the given connection, each in a schema and on a small connection pool of its own.</summary>
public sealed class FreshPostgresMemories(string connection)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            new PostgresDepartmentMemory(
                PooledConnection(connection),
                $"department_{Guid.NewGuid():N}"
            )
        )
    )
{
    private const int POOL_SIZE = 12;

    /// <summary>The connection string with a pool that drops its idle connections within the second.</summary>
    private static string PooledConnection(string connection) =>
        new NpgsqlConnectionStringBuilder(connection)
        {
            MaxPoolSize = POOL_SIZE,
            ConnectionIdleLifetime = 1,
            ConnectionPruningInterval = 1
        }.ConnectionString;
}
