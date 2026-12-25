using Apia.Memory;
using Apia.Test.Shared.Databases;
using Npgsql;

namespace Apia.Test.Shared.Backends;

/// <summary>Empty memories on a Postgres server, each in a new schema.</summary>
// Each memory asks every query twice, to find answers that change by themselves.
public sealed class FreshPostgresMemories(IServer server, Func<string, string, IMemory> postgresMemory)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            postgresMemory(
                PooledConnection(server.ConnectionString()),
                $"apia_{Guid.NewGuid():N}"
            )
        )
    )
{
    private const int POOL_SIZE = 12;

    /// <summary>The connection string with a pool that closes idle connections after one second.</summary>
    private static string PooledConnection(string connection) =>
        new NpgsqlConnectionStringBuilder(connection)
        {
            MaxPoolSize = POOL_SIZE,
            ConnectionIdleLifetime = 1,
            ConnectionPruningInterval = 1
        }.ConnectionString;
}
