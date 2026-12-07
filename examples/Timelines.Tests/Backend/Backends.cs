using Xunit;

namespace Timelines.Tests.Backend;

/// <summary>Every backend the use cases run against, an unreachable one included so that it is named.</summary>
public sealed class Backends : TheoryData<IFreshMemories>
{
    public Backends()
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
            ? new UnreachablePostgres(
                "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            )
            : new FreshPostgresMemories(connection);
}
