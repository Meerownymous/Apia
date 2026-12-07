using Apia.Composition;
using Apia.Identity;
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
            $"apia_{Guid.NewGuid():N}",
            new EmptyIdentities()
                .With(new PostIdentity())
        )
            .Branches()
            .Branch();

        Assert.Contains(
            "With<Post>(",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                {
                    await branch.Save(
                        new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UtcNow)
                    );
                    await branch.Commit();
                })
            ).Message
        );
    }

    [SkippableFact]
    public async Task Vault_Entity_Fails_ForATypeNoIdentityNamesAndMartenFindsNoIdIn()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");

        await Assert.ThrowsAsync<InvalidDocumentException>(
            () =>
                new PostgresMemory(
                    $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                    $"apia_{Guid.NewGuid():N}"
                )
                    .Recall()
                    .Vault<Note>()
                    .Entity(Guid.NewGuid())
        );
    }

    [SkippableFact]
    public async Task Vault_Entity_Fails_ForAHandWrittenIdentityWhereMartenFindsNoId()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");

        await Assert.ThrowsAsync<InvalidDocumentException>(
            () =>
                new PostgresMemory(
                    $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                    $"apia_{Guid.NewGuid():N}",
                    new EmptyIdentities()
                        .With(new PostIdentity())
                )
                    .Recall()
                    .Vault<Post>()
                    .Entity(Guid.NewGuid())
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Fails_ForARemovalOfATypeGivenNoIdentity()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var branch = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}"
        )
            .Branches()
            .Branch();
        await branch.Delete<Note>(Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidDocumentException>(() => branch.Commit());
    }

    [SkippableFact]
    public async Task Branch_Commit_WritesToMartensDefaultSchema()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            new IdentityFor<User>(user => user.UserId),
            new IdentityFor<Post>(post => post.PostId)
        );
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var asked = database.CreateCommand(
            $"select count(*) from public.mt_doc_user where id = '{ada.UserId}'"
        );

        Assert.Equal(1L, await asked.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Branch_Commit_Fails_ForARemovalWhereMartenFindsNoId()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var branch = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            new EmptyIdentities()
                .With(new PostIdentity())
        )
            .Branches()
            .Branch();
        await branch.Delete<Post>(Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidDocumentException>(() => branch.Commit());
    }

    [SkippableFact]
    public async Task Vault_Entity_Finds_WhatAnotherMemorySaved_AsTheFirstThingAsked()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var storage = new PostgresStorage(
            $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}"
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seeding = new Blueprint(
            new IdentityFor<Post>(each => each.PostId)
        )
            .In(storage)
            .Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Commit();

        Assert.True(
            (
                await new Blueprint(
                    new IdentityFor<Post>(each => each.PostId)
                )
                    .In(storage)
                    .Recall()
                    .Vault<Post>()
                    .Entity(post.PostId)
            )
                .Match(_ => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Vault_Matching_ReadsThePrimaryKey_ForAConditionOnTheIdMember()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new IdentityFor<Post>(post => post.PostId)
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(id, Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        // The document now names another id than its row, so only a search of the row's key finds it.
        await using var parted = database.CreateCommand(
            $"update {schema}.mt_doc_post set data = jsonb_set(data, '{{PostId}}', to_jsonb(gen_random_uuid()))"
        );
        await parted.ExecuteNonQueryAsync();

        Assert.True(
            await memory.Recall()
                .Vault<Post>()
                .Matching(post => post.PostId == id)
                .AnyAsync()
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Removes_AsTheFirstThingAskedOfAMemory()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var storage = new PostgresStorage(
            $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}"
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seeding = new Blueprint(
            new IdentityFor<Post>(each => each.PostId)
        )
            .In(storage)
            .Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Commit();
        var memory = new Blueprint(
            new IdentityFor<Post>(each => each.PostId)
        )
            .In(storage);
        var removing = memory.Branches()
            .Branch();
        await removing.Delete<Post>(post.PostId);
        await removing.Commit();

        Assert.True(
            (
                await memory.Recall()
                    .Vault<Post>()
                    .Entity(post.PostId)
            )
                .Match(_ => false, _ => true)
        );
    }

    [SkippableFact]
    public async Task Vault_Entity_Answers_WhenManyReadsAreTheFirstThingAsked()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var storage = new PostgresStorage(
            $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}"
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seeding = new Blueprint(
            new IdentityFor<Post>(each => each.PostId)
        )
            .In(storage)
            .Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Commit();
        var found = 0;
        foreach (var round in Enumerable.Range(0, 10))
        {
            var memory = new Blueprint(
                new IdentityFor<Post>(each => each.PostId)
            )
                .In(storage);
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var reads = Enumerable.Range(0, 4)
                .Select(_ => Task.Run(async () =>
                {
                    await gate.Task;
                    return (
                        await memory.Recall()
                            .Vault<Post>()
                            .Entity(post.PostId)
                    )
                        .Match(_ => 1, _ => 0);
                }))
                .ToList();
            gate.SetResult();
            found += (await Task.WhenAll(reads))
                .Sum();
        }

        Assert.Equal(40, found);
    }

    [SkippableFact]
    public async Task Branch_Commit_WaitsForItsTurn_WhereThePoolIsTaken()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};Maximum Pool Size=2;Timeout=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EmptyIdentities()
                .With<User>(user => user.UserId)
        );
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seeding.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var slowed = database.CreateCommand(
            $"create function {schema}.slowed() returns trigger language plpgsql as "
            + "$$ begin perform pg_sleep(0.8); return new; end $$; "
            + $"create trigger slowed before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.slowed()"
        );
        await slowed.ExecuteNonQueryAsync();

        Assert.Equal(
            8,
            (
                await Task.WhenAll(
                    Enumerable.Range(0, 8)
                        .Select(async index =>
                        {
                            var branch = memory.Branches()
                                .Branch();
                            await branch.Save(
                                new User(Guid.NewGuid(), $"user-{index}")
                            );
                            return await branch.Commit();
                        })
                )
            )
                .Count(outcome => outcome.Match(_ => true, _ => false))
        );
    }

    [SkippableTheory]
    [InlineData("", true)]
    [InlineData("Max Auto Prepare=0;", false)]
    public async Task Branch_Commit_PreparesStatements_UnlessTheConnectionStringSaysOtherwise(
        string setting, bool prepared
    )
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};{setting}Maximum Pool Size=1;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EmptyIdentities()
                .With<User>(user => user.UserId)
        );
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seeding.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var watched = database.CreateCommand(
            $"create table {schema}.prepared (statements bigint); "
            + $"create function {schema}.counted() returns trigger language plpgsql as "
            + $"$$ begin insert into {schema}.prepared select count(*) from pg_prepared_statements; return new; end $$; "
            + $"create trigger counted before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.counted()"
        );
        await watched.ExecuteNonQueryAsync();
        foreach (var index in Enumerable.Range(0, 12))
        {
            var branch = memory.Branches()
                .Branch();
            await branch.Save(
                new User(Guid.NewGuid(), $"user-{index}")
            );
            await branch.Commit();
        }
        await using var asked = database.CreateCommand($"select max(statements) from {schema}.prepared");

        Assert.Equal(prepared, (long)(await asked.ExecuteScalarAsync())! > 0);
    }

    [SkippableFact]
    public async Task Vault_All_HoldsNoMoreConnectionsThanTheBoundedPool()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var memory = new PostgresMemory(
            $"{connection};Timeout=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            new EmptyIdentities()
                .With<User>(user => user.UserId)
        );
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seeding.Commit();
        var streams = Enumerable.Range(0, 20)
            .Select(_ =>
                memory.Recall()
                    .Vault<User>()
                    .All()
                    .GetAsyncEnumerator()
            )
            .ToList();
        foreach (var stream in streams)
            await stream.MoveNextAsync();
        var refused = await Record.ExceptionAsync(() =>
            memory.Recall()
                .Vault<User>()
                .Entity(Guid.NewGuid())
        );
        foreach (var stream in streams)
            await stream.DisposeAsync();

        Assert.IsType<NpgsqlException>(refused);
    }
}
