using Apia.Memory.Store;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>
/// Fresh memories over every backend: on their own stores, with posts in a store of their own or seldom written, and
/// on a Postgres replica.
/// </summary>
public sealed class FreshMemoriesBundle : TheoryData<IFreshMemories>
{
    public FreshMemoriesBundle()
    {
        Add(new FreshRamMemories());
        Add(new PostStoreRamMemories());
        Add(new FreshFileMemories());
        Add(new PostStoreFileMemories());
        Add(
            new FreshRamMemories([new SeldomWrittenFeature()])
        );
        Add(
            new FreshFileMemories([new SeldomWrittenFeature()])
        );
        Add(
            Postgres(Connection(), connection => new FreshPostgresMemories(connection))
        );
        Add(
            Postgres(Connection(), connection => new PostStorePostgresMemories(connection))
        );
        Add(
            Postgres(Connection(), connection => new ReplicaPostgresMemories(connection))
        );
        Add(
            Postgres(
                Connection(),
                connection =>
                    new FreshPostgresMemories(
                        connection,
                        [new SeldomWrittenFeature()]
                    )
            )
        );
    }

    private static string Connection() => Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;

    private static IFreshMemories Postgres(string connection, Func<string, IFreshMemories> connectionAsMemories) =>
        connection.Length == 0
            ? new UnreachableFreshMemories(
                "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            )
            : connectionAsMemories(connection);
}
