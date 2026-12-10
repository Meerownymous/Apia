using Xunit;

namespace Apia.Tests.Backend;

/// <summary>
/// Fresh memories over every backend, unreachable ones included by name, each once on its own stores and once with
/// posts kept by a store of their own.
/// </summary>
public sealed class FreshMemoriesBundle : TheoryData<IFreshMemories>
{
    public FreshMemoriesBundle()
    {
        Add(new FreshRamMemories());
        Add(new FreshRamMemoriesWithPostStore());
        Add(new FreshFileMemories());
        Add(new FreshFileMemoriesWithPostStore());
        Add(
            Postgres(Connection(), connection => new FreshPostgresMemories(connection))
        );
        Add(
            Postgres(Connection(), connection => new FreshPostgresMemoriesWithPostStore(connection))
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
