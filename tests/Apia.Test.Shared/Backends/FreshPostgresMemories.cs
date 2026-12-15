using Apia.Memory;
using Npgsql;

namespace Apia.Test.Shared.Backends;

/// <summary>Fresh memories in Postgres, each in a schema of its own, which ask each query twice.</summary>
public sealed class FreshPostgresMemories(string connection, Func<string, string, IMemory> postgresMemory)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            postgresMemory(
                PooledConnection(connection),
                $"apia_{Guid.NewGuid():N}"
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
