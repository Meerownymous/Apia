using Apia.Test.Shared.Databases;
using System.Runtime.CompilerServices;
using Apia.Postgres;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class DatabaseGuardTests
{
    [SkippableFact]
    public async Task Run_AdmitsAsManyCommitsAtOnce_AsItIsWide()
    {
        var connection = new PostgresServer()
            .Connection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var notedCounts = new List<int>();
        await using var database = NpgsqlDataSource.Create(connection);
        var memory = new GuardedUserMemory(
            connection,
            schema,
            new WorkCountNotingGuard(
                new DatabaseGuard(database, $"commits-{Guid.NewGuid():N}", 2),
                notedCounts
            )
        );
        await new Seed<User>(
            new User(Guid.NewGuid(), "seed")
        ).Plant(memory);
        // Each insert of a user takes fifty milliseconds.
        await using (var slowing = database.CreateCommand(
            $"create function {schema}.slowed() returns trigger language plpgsql as "
            + "$$ begin perform pg_sleep(0.05); return new; end $$; "
            + $"create trigger slowed before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.slowed()"
        ))
            await slowing.ExecuteNonQueryAsync();
        await Task.WhenAll(
            Enumerable.Range(0, 16)
                .Select(index =>
                    new Seed<User>(
                        new User(Guid.NewGuid(), $"user-{index}")
                    ).Plant(memory)
                )
        );

        Assert.Equal(2, notedCounts.Max());
    }

    [SkippableFact]
    public async Task Run_AdmitsAsManyCommitsAtOnce_AsItIsWide_AcrossTwoMemoriesOverOneDatabase()
    {
        var connection = new PostgresServer()
            .Connection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var name = $"commits-{Guid.NewGuid():N}";
        var notedCounts = new List<int>();
        var insideCount = new StrongBox<int>();
        await using var firstDatabase = NpgsqlDataSource.Create(connection);
        await using var secondDatabase = NpgsqlDataSource.Create(connection);
        var firstMemory = new GuardedUserMemory(
            connection,
            schema,
            new WorkCountNotingGuard(
                new DatabaseGuard(firstDatabase, name, 2),
                notedCounts,
                insideCount
            )
        );
        var secondMemory = new GuardedUserMemory(
            connection,
            schema,
            new WorkCountNotingGuard(
                new DatabaseGuard(secondDatabase, name, 2),
                notedCounts,
                insideCount
            )
        );
        await new Seed<User>(
            new User(Guid.NewGuid(), "first seed")
        ).Plant(firstMemory);
        await new Seed<User>(
            new User(Guid.NewGuid(), "second seed")
        ).Plant(secondMemory);
        // Each insert of a user takes fifty milliseconds.
        await using (var slowing = firstDatabase.CreateCommand(
            $"create function {schema}.slowed() returns trigger language plpgsql as "
            + "$$ begin perform pg_sleep(0.05); return new; end $$; "
            + $"create trigger slowed before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.slowed()"
        ))
            await slowing.ExecuteNonQueryAsync();
        await Task.WhenAll(
            Enumerable.Range(0, 16)
                .Select(index =>
                    new Seed<User>(
                        new User(Guid.NewGuid(), $"user-{index}")
                    ).Plant(
                        index % 2 == 0
                            ? firstMemory
                            : secondMemory
                    )
                )
        );

        Assert.Equal(2, notedCounts.Max());
    }

    [SkippableFact]
    public async Task Run_GivesTheTurnBack_WhenTheConnectionOfItsHolderEnds()
    {
        var connection = new PostgresServer()
            .Connection();
        var name = $"commits-{Guid.NewGuid():N}";
        var holder = $"apia-holder-{Guid.NewGuid():N}";
        await using var holderDatabase = NpgsqlDataSource.Create($"{connection};Application Name={holder}");
        await using var database = NpgsqlDataSource.Create(connection);
        var taken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var holding = new DatabaseGuard(holderDatabase, name, 1)
            .Run(async () =>
            {
                taken.SetResult();
                await stopped.Task;
                return 0;
            });
        await taken.Task;
        await using (var stopping = database.CreateCommand(
            $"select pg_terminate_backend(pid) from pg_stat_activity where application_name = '{holder}'"
        ))
            await stopping.ExecuteNonQueryAsync();
        var outcome = await new Seed<User>(
            new User(Guid.NewGuid(), "Ada")
        ).Plant(
            new GuardedUserMemory(
                connection,
                $"apia_{Guid.NewGuid():N}",
                new DatabaseGuard(database, name, 1)
            )
        );
        stopped.SetResult();
        await Record.ExceptionAsync(() => holding);

        Assert.True(
            outcome.Match(committed => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Run_HoldsAllItsTurnsThroughOneConnection()
    {
        var connection = new PostgresServer()
            .Connection();
        var holder = $"apia-holder-{Guid.NewGuid():N}";
        await using var holderDatabase = NpgsqlDataSource.Create($"{connection};Application Name={holder}");
        await using var database = NpgsqlDataSource.Create(connection);
        var guard = new DatabaseGuard(holderDatabase, $"commits-{Guid.NewGuid():N}", 4);
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var taken = Enumerable.Range(0, 4)
            .Select(_ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();
        var holding = taken.Select(each =>
            guard.Run(async () =>
            {
                each.SetResult();
                await stopped.Task;
                return 0;
            })
        ).ToArray();
        await Task.WhenAll(
            taken.Select(each => each.Task)
        );
        await using var counting = database.CreateCommand(
            $"select count(*) from pg_stat_activity where application_name = '{holder}'"
        );
        await using var rows = await counting.ExecuteReaderAsync();
        await rows.ReadAsync();
        var connections = rows.GetInt64(0);
        stopped.SetResult();
        await Task.WhenAll(holding);

        Assert.Equal(1L, connections);
    }

    [SkippableFact]
    public async Task Run_GivesATurnToAnotherProcess_WhileItsOwnCallersKeepItBusy()
    {
        var connection = new PostgresServer()
            .Connection();
        var name = $"commits-{Guid.NewGuid():N}";
        await using var busyDatabase = NpgsqlDataSource.Create(connection);
        await using var otherDatabase = NpgsqlDataSource.Create(connection);
        var busy = new DatabaseGuard(busyDatabase, name, 1);
        using var stop = new CancellationTokenSource();
        var working = Enumerable.Range(0, 4)
            .Select(_ =>
                Task.Run(async () =>
                {
                    while (!stop.IsCancellationRequested)
                        await busy.Run(async () =>
                        {
                            await Task.Delay(1);
                            return 0;
                        });
                })
            ).ToArray();
        await Task.Delay(200);
        var other = new DatabaseGuard(otherDatabase, name, 1)
            .Run(() => Task.FromResult(true));
        var first = await Task.WhenAny(
            other,
            Task.Delay(
                TimeSpan.FromSeconds(5)
            )
        );
        stop.Cancel();
        await Task.WhenAll(working);

        Assert.Same(other, first);
    }
}
