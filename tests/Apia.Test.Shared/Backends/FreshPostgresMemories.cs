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
                WithShortLivedPool(server.ConnectionString()),
                $"apia_{Guid.NewGuid():N}"
            )
        )
    )
{
    private const int POOL_SIZE = 12;

    private static string WithShortLivedPool(string connection) =>
        new NpgsqlConnectionStringBuilder(connection)
        {
            MaxPoolSize = POOL_SIZE,
            ConnectionIdleLifetime = 1,
            ConnectionPruningInterval = 1
        }.ConnectionString;
}
