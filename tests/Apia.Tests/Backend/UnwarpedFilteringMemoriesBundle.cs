using Apia.Memory.Store;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories over every backend whose posts allow unwarped filtering.</summary>
public sealed class UnwarpedFilteringMemoriesBundle : TheoryData<IFreshMemories>
{
    public UnwarpedFilteringMemoriesBundle()
    {
        Add(
            new FreshRamMemories([new UnwarpedFilteringFeature()])
        );
        Add(
            new FreshFileMemories([new UnwarpedFilteringFeature()])
        );
        Add(
            Postgres(Connection(), connection => new FreshPostgresMemories(connection, [new UnwarpedFilteringFeature()]))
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
