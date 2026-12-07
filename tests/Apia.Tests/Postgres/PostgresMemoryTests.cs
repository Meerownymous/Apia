using Apia.Composition;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Postgres;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten.Exceptions;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>What a Postgres memory composed from a connection string brings with it, on a real database.</summary>
public sealed class PostgresMemoryTests
{
    [SkippableFact]
    public async Task Branch_Commit_Fails_ForAnIdentityNamingNoMember()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var branch = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            new EmptyIdentities().With(new PostId()),
            $"apia_{Guid.NewGuid():N}").Branches().Branch();

        Assert.Contains(
            "With<Post>(",
            (await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UtcNow));
                await branch.Commit();
            })).Message);
    }

    [SkippableFact]
    public async Task Vault_Entity_Fails_ForATypeNoIdentityNamesAndMartenFindsNoIdIn()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            new EmptyIdentities(),
            $"apia_{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<InvalidDocumentException>(
            () => memory.Recall().Vault<Note>().Entity(Guid.NewGuid()));
    }

    [SkippableFact]
    public async Task Branch_Commit_WaitsForItsTurn_WhereThePoolIsTaken()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};Maximum Pool Size=2;Timeout=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            new EmptyIdentities().With<User>(user => user.UserId),
            schema);
        var seeding = memory.Branches().Branch();
        await seeding.Save(new User(Guid.NewGuid(), "seed"));
        await seeding.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var slowed = database.CreateCommand(
            $"create function {schema}.slowed() returns trigger language plpgsql as "
            + "$$ begin perform pg_sleep(0.8); return new; end $$; "
            + $"create trigger slowed before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.slowed()");
        await slowed.ExecuteNonQueryAsync();

        Assert.Equal(
            8,
            (await Task.WhenAll(Enumerable.Range(0, 8).Select(async index =>
            {
                var branch = memory.Branches().Branch();
                await branch.Save(new User(Guid.NewGuid(), $"user-{index}"));
                return await branch.Commit();
            }))).Count(outcome => outcome.Match(_ => true, _ => false)));
    }

    [SkippableFact]
    public async Task Branch_Commit_RunsOnPreparedStatements()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};Maximum Pool Size=1;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            new EmptyIdentities().With<User>(user => user.UserId),
            schema);
        var seeding = memory.Branches().Branch();
        await seeding.Save(new User(Guid.NewGuid(), "seed"));
        await seeding.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var watched = database.CreateCommand(
            $"create table {schema}.prepared (statements bigint); "
            + $"create function {schema}.counted() returns trigger language plpgsql as "
            + $"$$ begin insert into {schema}.prepared select count(*) from pg_prepared_statements; return new; end $$; "
            + $"create trigger counted before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.counted()");
        await watched.ExecuteNonQueryAsync();
        foreach (var index in Enumerable.Range(0, 12))
        {
            var branch = memory.Branches().Branch();
            await branch.Save(new User(Guid.NewGuid(), $"user-{index}"));
            await branch.Commit();
        }
        await using var asked = database.CreateCommand($"select max(statements) from {schema}.prepared");

        Assert.True((long)(await asked.ExecuteScalarAsync())! > 0);
    }

    [SkippableFact]
    public async Task Branch_Commit_PreparesNothing_WhereTheConnectionStringSaysSo()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};Maximum Pool Size=1;Max Auto Prepare=0;Application Name=unprepared;"
            + "Connection Idle Lifetime=1;Connection Pruning Interval=1",
            new EmptyIdentities().With<User>(user => user.UserId),
            schema);
        var seeding = memory.Branches().Branch();
        await seeding.Save(new User(Guid.NewGuid(), "seed"));
        await seeding.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var watched = database.CreateCommand(
            $"create table {schema}.prepared (statements bigint); "
            + $"create function {schema}.counted() returns trigger language plpgsql as "
            + $"$$ begin insert into {schema}.prepared select count(*) from pg_prepared_statements; return new; end $$; "
            + $"create trigger counted before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.counted()");
        await watched.ExecuteNonQueryAsync();
        foreach (var index in Enumerable.Range(0, 12))
        {
            var branch = memory.Branches().Branch();
            await branch.Save(new User(Guid.NewGuid(), $"user-{index}"));
            await branch.Commit();
        }
        await using var asked = database.CreateCommand($"select max(statements) from {schema}.prepared");

        Assert.Equal(0L, await asked.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Vault_All_HoldsNoMoreConnectionsThanTheBoundedPool()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var memory = new PostgresMemory(
            $"{connection};Timeout=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            new EmptyIdentities().With<User>(user => user.UserId),
            $"apia_{Guid.NewGuid():N}");
        var seeding = memory.Branches().Branch();
        await seeding.Save(new User(Guid.NewGuid(), "seed"));
        await seeding.Commit();
        var streams = Enumerable.Range(0, 20)
            .Select(_ => memory.Recall().Vault<User>().All().GetAsyncEnumerator())
            .ToList();
        foreach (var stream in streams)
            await stream.MoveNextAsync();
        var refused = await Record.ExceptionAsync(() => memory.Recall().Vault<User>().Entity(Guid.NewGuid()));
        foreach (var stream in streams)
            await stream.DisposeAsync();

        Assert.IsType<NpgsqlException>(refused);
    }
}
