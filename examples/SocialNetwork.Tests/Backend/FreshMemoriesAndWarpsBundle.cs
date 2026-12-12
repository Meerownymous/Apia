using Apia.Query;
using Apia.Test.Shared.Backends;
using SocialNetwork.Backend;
using Xunit;

namespace SocialNetwork.Tests.Backend;

/// <summary>
/// Fresh memories on every backend, each beside the warps that answer its queries there: none on
/// RAM and in files, and on Postgres the social network's own, each verifying its answer against the one of its query.
/// </summary>
public sealed class FreshMemoriesAndWarpsBundle : TheoryData<IFreshMemories, IWarps>
{
    /// <summary>The memories and warps, on Postgres where APIA_POSTGRES_CONNECTION names a database.</summary>
    public FreshMemoriesAndWarpsBundle()
        : this(
            Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty,
            $"apia_{Guid.NewGuid():N}"
        )
    {
    }

    /// <summary>The memories and warps, on Postgres in the given schema of the database at the connection string.</summary>
    private FreshMemoriesAndWarpsBundle(string connection, string schema)
    {
        Add(
            new FreshRamMemories(() => new RamSocialNetworkMemory()),
            new EmptyWarps()
        );
        Add(
            new FreshFileMemories(directory => new FileSocialNetworkMemory(directory)),
            new EmptyWarps()
        );
        Add(
            PostgresMemories(connection, schema),
            new AnswerVerifyingWarps(
                new PostgresSocialNetworkWarps(connection, schema)
            )
        );
    }

    /// <summary>The Postgres fresh memories in the schema, unreachable ones where no connection is named.</summary>
    private static IFreshMemories PostgresMemories(string connection, string schema) =>
        connection.Length == 0
            ? new UnreachableFreshMemories(
                "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            )
            : new FreshPostgresMemories(
                connection,
                (pooledConnection, _) => new PostgresSocialNetworkMemory(pooledConnection, schema)
            );
}
