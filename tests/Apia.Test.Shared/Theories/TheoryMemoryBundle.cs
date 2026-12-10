using Apia.Query;
using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory on every backend, Postgres where APIA_POSTGRES_CONNECTION names a database.</summary>
public sealed class TheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    /// <summary>The theory memories whose memories answer every query by its own implementation.</summary>
    public TheoryMemoryBundle()
    {
        Add(new RamTheoryMemory());
        Add(new FileTheoryMemory());
        Add(
            Postgres(
                Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty,
                connection => new PostgresTheoryMemory(connection)
            )
        );
    }

    /// <summary>The theory memories whose memories answer through the given warps.</summary>
    public TheoryMemoryBundle(IWarps warps)
    {
        Add(
            new RamTheoryMemory(warps)
        );
        Add(
            new FileTheoryMemory(warps)
        );
        Add(
            Postgres(
                Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty,
                connection => new PostgresTheoryMemory(connection, warps)
            )
        );
    }

    /// <summary>The Postgres theory memory over the connection, an unreachable one where none is named.</summary>
    private static ITheoryMemory Postgres(string connection, Func<string, ITheoryMemory> connectionAsMemory) =>
        connection.Length == 0
            ? new UnreachableTheoryMemory(
                "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            )
            : connectionAsMemory(connection);
}
