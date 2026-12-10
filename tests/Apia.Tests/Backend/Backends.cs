using Xunit;

namespace Apia.Tests.Backend;

/// <summary>
/// Theory memories over every backend, unreachable ones included by name, each once on its own stores and once with
/// posts kept by a store of their own.
/// </summary>
public sealed class Backends : TheoryData<ITheoryMemories>
{
    public Backends()
    {
        Add(new RamMemories());
        Add(new RamMemoriesWithPostStore());
        Add(new FileMemories());
        Add(new FileMemoriesWithPostStore());
        Add(
            Postgres(Connection(), connection => new PostgresMemories(connection))
        );
        Add(
            Postgres(Connection(), connection => new PostgresMemoriesWithPostStore(connection))
        );
    }

    private static string Connection() => Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;

    private static ITheoryMemories Postgres(string connection, Func<string, ITheoryMemories> reached) =>
        connection.Length == 0
            ? new UnreachablePostgres(
                "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            )
            : reached(connection);
}
