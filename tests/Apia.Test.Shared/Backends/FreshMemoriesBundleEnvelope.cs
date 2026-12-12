using Apia.Memory;
using Xunit;

namespace Apia.Test.Shared.Backends;

/// <summary>Fresh memories on every backend, Postgres where APIA_POSTGRES_CONNECTION names a database.</summary>
public abstract class FreshMemoriesBundleEnvelope : TheoryData<IFreshMemories>
{
    /// <summary>The fresh memories that the given functions make on RAM, in a directory and in a Postgres schema.</summary>
    public FreshMemoriesBundleEnvelope(
        Func<IMemory> ramMemory,
        Func<string, IMemory> directoryAsMemory,
        Func<string, string, IMemory> postgresMemory
    )
    {
        Add(
            new FreshRamMemories(ramMemory)
        );
        Add(
            new FreshFileMemories(directoryAsMemory)
        );
        Add(
            Postgres(
                Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty,
                postgresMemory
            )
        );
    }

    /// <summary>The Postgres fresh memories over the connection, unreachable ones where none is named.</summary>
    private static IFreshMemories Postgres(string connection, Func<string, string, IMemory> postgresMemory) =>
        connection.Length == 0
            ? new UnreachableFreshMemories(
                "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            )
            : new FreshPostgresMemories(connection, postgresMemory);
}
