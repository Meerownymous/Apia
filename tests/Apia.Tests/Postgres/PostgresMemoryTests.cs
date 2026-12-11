using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Theories;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using JasperFx;
using Marten.Exceptions;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>What a Postgres memory brings with it, on a real database.</summary>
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
            new EntityBlueprint<Post>(new PostIdentity())
        )
            .Branches()
            .Branch();

        Assert.Contains(
            "new EntityBlueprint<Post>(",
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
    public async Task Entities_Entity_Fails_ForAnEntityNoIdentityNamesAndMartenFindsNoIdIn()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");

        await Assert.ThrowsAsync<InvalidDocumentException>(
            () =>
                new PostgresMemory(
                    $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                    $"apia_{Guid.NewGuid():N}"
                )
                    .Entity<Note>(Guid.NewGuid())
        );
    }

    [SkippableFact]
    public async Task Entities_Entity_Fails_ForAHandWrittenIdentityWhereMartenFindsNoId()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");

        await Assert.ThrowsAsync<InvalidDocumentException>(
            () =>
                new PostgresMemory(
                    $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                    $"apia_{Guid.NewGuid():N}",
                    new EntityBlueprint<Post>(new PostIdentity())
                )
                    .Entity<Post>(Guid.NewGuid())
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Fails_ForARemovalOfAnEntityGivenNoIdentity()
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
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            new EntityBlueprint<User>(user => user.UserId),
            new EntityBlueprint<Post>(post => post.PostId)
        )
            .Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var command = database.CreateCommand(
            $"select count(*) from public.mt_doc_user where id = '{ada.UserId}'"
        );

        Assert.Equal(1L, await command.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Branch_Commit_Fails_ForARemovalWhereMartenFindsNoId()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var branch = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            new EntityBlueprint<Post>(new PostIdentity())
        )
            .Branches()
            .Branch();
        await branch.Delete<Post>(Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidDocumentException>(() => branch.Commit());
    }

    [SkippableFact]
    public async Task Entities_Entity_Finds_WhatAnotherMemorySaved_AsTheFirstThingAsked()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var backend = new PostgresTheoryMemory(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seedingBranch = new EntityBlueprint<Post>(each => each.PostId)
            .In(backend)
            .Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();

        Assert.True(
            (
                await new EntityBlueprint<Post>(each => each.PostId)
                    .In(backend)
                    .Entity<Post>(post.PostId)
            )
                .Match(_ => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Entities_Matching_ReadsThePrimaryKey_ForAConditionOnTheIdMember()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<Post>(post => post.PostId)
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
        await using var command = database.CreateCommand(
            $"update {schema}.mt_doc_post set data = jsonb_set(data, '{{PostId}}', to_jsonb(gen_random_uuid()))"
        );
        await command.ExecuteNonQueryAsync();

        Assert.True(
            await memory.Matching<Post>(post => post.PostId == id)
                .AnyAsync()
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Removes_AsTheFirstThingAskedOfAMemory()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var backend = new PostgresTheoryMemory(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seedingBranch = new EntityBlueprint<Post>(each => each.PostId)
            .In(backend)
            .Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var memory = new EntityBlueprint<Post>(each => each.PostId)
            .In(backend);
        var removingBranch = memory.Branches()
            .Branch();
        await removingBranch.Delete<Post>(post.PostId);
        await removingBranch.Commit();

        Assert.True(
            (
                await memory.Entity<Post>(post.PostId)
            )
                .Match(_ => false, _ => true)
        );
    }

    [SkippableFact]
    public async Task Entities_Entity_Answers_WhenManyReadsAreTheFirstThingAsked()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var backend = new PostgresTheoryMemory(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seedingBranch = new EntityBlueprint<Post>(each => each.PostId)
            .In(backend)
            .Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var count = 0;
        foreach (var round in Enumerable.Range(0, 10))
        {
            var memory = new EntityBlueprint<Post>(each => each.PostId)
                .In(backend);
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var reads = Enumerable.Range(0, 4)
                .Select(_ => Task.Run(async () =>
                {
                    await gate.Task;
                    return (
                        await memory.Entity<Post>(post.PostId)
                    )
                        .Match(_ => 1, _ => 0);
                }))
                .ToList();
            gate.SetResult();
            count += (await Task.WhenAll(reads))
                .Sum();
        }

        Assert.Equal(40, count);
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
            new EntityBlueprint<User>(user => user.UserId)
        );
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seedingBranch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var command = database.CreateCommand(
            $"create function {schema}.slowed() returns trigger language plpgsql as "
            + "$$ begin perform pg_sleep(0.8); return new; end $$; "
            + $"create trigger slowed before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.slowed()"
        );
        await command.ExecuteNonQueryAsync();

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
            new EntityBlueprint<User>(user => user.UserId)
        );
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seedingBranch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var command = database.CreateCommand(
            $"create table {schema}.prepared (statements bigint); "
            + $"create function {schema}.counted() returns trigger language plpgsql as "
            + $"$$ begin insert into {schema}.prepared select count(*) from pg_prepared_statements; return new; end $$; "
            + $"create trigger counted before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.counted()"
        );
        await command.ExecuteNonQueryAsync();
        foreach (var index in Enumerable.Range(0, 12))
        {
            var branch = memory.Branches()
                .Branch();
            await branch.Save(
                new User(Guid.NewGuid(), $"user-{index}")
            );
            await branch.Commit();
        }
        await using var countCommand = database.CreateCommand($"select max(statements) from {schema}.prepared");

        Assert.Equal(prepared, (long)(await countCommand.ExecuteScalarAsync())! > 0);
    }

    [SkippableFact]
    public async Task Entities_All_HoldsNoMoreConnectionsThanTheBoundedPool()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var memory = new PostgresMemory(
            $"{connection};Timeout=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            new EntityBlueprint<User>(user => user.UserId)
        );
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seedingBranch.Commit();
        var streams = Enumerable.Range(0, 20)
            .Select(_ =>
                memory.All<User>()
                    .GetAsyncEnumerator()
            )
            .ToList();
        foreach (var stream in streams)
            await stream.MoveNextAsync();
        var exception = await Record.ExceptionAsync(() =>
            memory.Entity<User>(Guid.NewGuid())
        );
        foreach (var stream in streams)
            await stream.DisposeAsync();

        Assert.IsType<NpgsqlException>(exception);
    }

    [SkippableFact]
    public async Task Branch_Commit_RunsThroughTheTurnItWasGiven()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var flight = new List<int>();
        var branch = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<User>()
                    .Identity(user => user.UserId);
            }),
            new EmptyWarps(),
            new WorkCountNotingGuard(
                new ProcessGuard(
                    new SemaphoreSlim(1, 1)
                ),
                flight
            ),
            new ExampleBlueprint()
        )
            .Branches()
            .Branch();
        await branch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await branch.Commit();

        Assert.Single(flight);
    }

    [SkippableFact]
    public async Task Branch_Commit_OpensNoMoreTransactionsAtOnce_ThanTheTurnAdmits()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var flight = new List<int>();
        var branches = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<User>()
                    .Identity(user => user.UserId);
            }),
            new EmptyWarps(),
            new WorkCountNotingGuard(
                new ProcessGuard(
                    new SemaphoreSlim(2, 2)
                ),
                flight
            ),
            new ExampleBlueprint()
        )
            .Branches();
        await Task.WhenAll(
            Enumerable.Range(0, 16)
                .Select(async index =>
                {
                    var branch = branches.Branch();
                    await branch.Save(
                        new User(Guid.NewGuid(), $"user-{index}")
                    );
                    await branch.Commit();
                })
        );

        Assert.Equal(2, flight.Max());
    }

    [SkippableFact]
    public async Task Branch_Commit_CreatesTheTablesItNeeds_WhenTheTurnIsAsWideAsThePool()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var branches = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(
                    $"{connection};Maximum Pool Size=2;Timeout=3;Connection Idle Lifetime=1;Connection Pruning Interval=1"
                );
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<User>()
                    .Identity(user => user.UserId);
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(2, 2)
            ),
            new ExampleBlueprint()
        )
            .Branches();

        Assert.Equal(
            16,
            (
                await Task.WhenAll(
                    Enumerable.Range(0, 16)
                        .Select(async index =>
                        {
                            var branch = branches.Branch();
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

    [SkippableFact]
    public async Task Branch_Commit_IsStale_WhenAPostWasStoredThatAWarpCountsByAStatement()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var schema = $"apia_{Guid.NewGuid():N}";
        var author = Guid.NewGuid();
        var branches = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EmptyWarps()
                .With(
                    new StatementPostCountWarp(connection, schema)
                ),
            new EntityBlueprint<Post>(post => post.PostId)
        )
            .Branches();
        var firstBranch = branches.Branch();
        await firstBranch.Save(
            new Post(Guid.NewGuid(), author, "the first", 0, DateTime.UtcNow)
        );
        await firstBranch.Commit();
        var countingBranch = branches.Branch();
        await countingBranch.Projection(
            new PostCountQuery(author)
        );
        var postingBranch = branches.Branch();
        await postingBranch.Save(
            new Post(Guid.NewGuid(), author, "the second", 0, DateTime.UtcNow)
        );
        await postingBranch.Commit();
        await countingBranch.Save(
            new Post(Guid.NewGuid(), author, "the third", 0, DateTime.UtcNow)
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new PostCountQuery(author)}") },
            await countingBranch.Commit()
                .Match(
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_IsCommitted_AfterARefusalBetweenTwoRows()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var schema = $"apia_{Guid.NewGuid():N}";
        var store = DocumentStore.For(options =>
        {
            options.Connection($"{connection};Maximum Pool Size=1;Max Auto Prepare=32;Auto Prepare Min Usages=2");
            options.DatabaseSchemaName = schema;
            options.Schema.For<User>()
                .Identity(user => user.UserId);
        });
        var branches = new PostgresMemory(
            store,
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new ExampleBlueprint()
        )
            .Branches();
        var formerUser = new User(Guid.NewGuid(), "former");
        var leavingUser = new User(Guid.NewGuid(), "leaving");
        var refusedUser = new User(Guid.NewGuid(), "refused");
        var seedingBranch = branches.Branch();
        foreach (var user in new[] { formerUser, leavingUser, refusedUser })
            await seedingBranch.Save(user);
        await seedingBranch.Commit();
        // The second deletion is the one Npgsql prepares.
        var warmingBranch = branches.Branch();
        await warmingBranch.Delete<User>(formerUser.UserId);
        await warmingBranch.Commit();
        var branch = branches.Branch();
        await branch.Entity<User>(leavingUser.UserId);
        await branch.Entity<User>(refusedUser.UserId);
        await branch.Delete<User>(leavingUser.UserId);
        // A view in place of the table hands over the row of one user and refuses that of the other, the first time.
        await using (var session = store.LightweightSession())
            await session.ExecuteAsync(
                new NpgsqlCommand(
                    $"""
                     alter table {schema}.mt_doc_user rename to hidden_users;
                     create sequence {schema}.readings;
                     create function {schema}.refused_once(version uuid) returns uuid language plpgsql as $$
                     begin
                         if nextval('{schema}.readings') = 1 then
                             raise exception using errcode = '40001';
                         end if;
                         return version;
                     end $$;
                     create view {schema}.mt_doc_user as
                         select id, mt_version from {schema}.hidden_users where data ->> 'Username' = 'leaving'
                         union all
                         select id, {schema}.refused_once(mt_version) from {schema}.hidden_users where data ->> 'Username' = 'refused';
                     create function {schema}.removed() returns trigger language plpgsql as $$
                     begin
                         delete from {schema}.hidden_users where id = old.id;
                         return old;
                     end $$;
                     create trigger removal instead of delete on {schema}.mt_doc_user
                         for each row execute function {schema}.removed();
                     """
                )
            );

        Assert.True(
            await branch.Commit()
                .Match(_ => true, _ => false)
        );
    }
}
