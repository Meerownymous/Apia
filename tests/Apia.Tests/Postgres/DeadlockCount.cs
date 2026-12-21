using System.Diagnostics;
using Apia.Memory.Branch;
using Apia.Test.Shared.Databases;
using Apia.Tests.Counting;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>The deadlocks that Postgres detects while pairs of commits race in a database of their own.</summary>
public sealed class DeadlockCount(
    Func<IBranch, Task> seeding, Func<IBranch, Task> firstStaging, Func<IBranch, Task> secondStaging
)
    : ICount
{
    private const int COMMIT_PAIRS = 10;

    /// <summary>How long the backends of a database take at most to end once their connections closed.</summary>
    private const int MAX_BACKEND_EXIT_MS = 10_000;

    public async Task<long> Number()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(
            variable,
            new PostgresServer()
                .ConnectionString()
        );
        var database = new TemporaryPostgresDatabase(variable);
        database.Create();
        try
        {
            var raced = $"{new EnvironmentVariables().GetValueOrDefault(variable, "")};Pooling=false";
            var deadlocksBefore = await Deadlocks(raced);
            // Without a pool the connections of the store end their backend once they close.
            using (var documents = new ExampleDocumentStore(raced))
            {
                var memory = new ExamplePostgresMemory(documents);
                foreach (var _ in Enumerable.Range(0, COMMIT_PAIRS))
                {
                    await memory.Commit(seeding);
                    await Task.WhenAll(
                        Task.Run(() => memory.Commit(firstStaging)),
                        Task.Run(() => memory.Commit(secondStaging))
                    );
                }
            }
            return await Deadlocks(raced) - deadlocksBefore;
        }
        finally
        {
            database.Drop();
        }
    }

    /// <summary>
    /// The deadlocks Postgres counted in the database, read once every other backend of it has ended.
    /// </summary>
    private static async Task<long> Deadlocks(string connection)
    {
        await using var source = NpgsqlDataSource.Create(connection);
        var patience = Stopwatch.StartNew();
        while (
            patience.ElapsedMilliseconds < MAX_BACKEND_EXIT_MS &&
            await new StatementCount(
                source,
                "select count(*) from pg_stat_activity where datname = current_database() and pid <> pg_backend_pid()"
            ).Number() > 0
        )
            await Task.Delay(50);
        await new StatementCount(source, "select count(*) from (select pg_stat_clear_snapshot()) cleared")
            .Number();
        return await new StatementCount(
            source,
            "select deadlocks from pg_stat_database where datname = current_database()"
        ).Number();
    }
}
