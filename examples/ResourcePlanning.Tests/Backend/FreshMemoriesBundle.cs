using Xunit;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Fresh memories over every backend, an unreachable one included by name.</summary>
public sealed class FreshMemoriesBundle : TheoryData<IFreshMemories>
{
    public FreshMemoriesBundle()
    {
        Add(new FreshRamMemories());
        Add(new FreshFileMemories());
        Add(
            Postgres(
                Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty
            )
        );
    }

    private static IFreshMemories Postgres(string connection) =>
        connection.Length == 0
            ? new UnreachableFreshMemories(
                "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            )
            : new FreshPostgresMemories(connection);
}
