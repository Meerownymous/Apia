using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Theories;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using JasperFx;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>What a Postgres memory brings with it, on a real database.</summary>
public sealed class PostgresMemoryTests
{
    [SkippableFact]
    public async Task All_HoldsThePostAnotherMemoryRewrote_WherePostsAreSeldomWritten()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var reading = SeldomWrittenPostMemory(connection, schema);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await reading.CommitOrThrow(branch => branch.Save(post));
        await reading.Entities<Post>()
            .All()
            .ToListAsync();
        await SeldomWrittenPostMemory(connection, schema)
            .CommitOrThrow(branch => branch.Save(post with { Content = "second" }));

        Assert.Equal(
            "second",
            await reading.Entities<Post>()
                .All()
                .Select(stored => stored.Content)
                .SingleAsync()
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Fails_ForAnIdentityNamingNoMember()
    {
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                $"apia_{Guid.NewGuid():N}",
                new EntityBlueprint<Post>(
                    new AsIdentity<Post>(post => post.PostId)
                )
            )
        ).NewBranch();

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
    public async Task Branch_Commit_Fails_ForABlobWhoseDetailsAnIdentityNamingNoMemberIdentifies()
    {
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                $"apia_{Guid.NewGuid():N}",
                new EntityBlueprint<Poster>(
                    new AsIdentity<Poster>(poster => poster.PosterId),
                    new BlobFeature(new RamContents())
                )
            )
        ).NewBranch();

        Assert.Contains(
            "new EntityBlueprint<Poster>(",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                {
                    await branch.Save<IBlob<Poster>>(
                        new AsBlob<Poster>(
                            new Poster(Guid.NewGuid(), "Night"),
                            new GivenContent(
                                new MemoryStream([1])
                            )
                        )
                    );
                    await branch.Commit();
                })
            ).Message
        );
    }

    [SkippableFact]
    public async Task Entities_Entity_Fails_ForAnIdentityNamingNoMember()
    {
        var connection = RequiredConnection();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () =>
                new DeterminismVerifyingMemory(
                    new PostgresMemory(
                        $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                        $"apia_{Guid.NewGuid():N}",
                        new EntityBlueprint<Post>(
                            new AsIdentity<Post>(post => post.PostId)
                        )
                    )
                ).Entities<Post>()
                    .Entity(Guid.NewGuid())
        );
    }

    [SkippableFact]
    public async Task Branch_Delete_Fails_ForAnIdentityNamingNoMember()
    {
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                $"apia_{Guid.NewGuid():N}",
                new EntityBlueprint<Post>(
                    new AsIdentity<Post>(post => post.PostId)
                )
            )
        ).NewBranch();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await branch.Delete<Post>(Guid.NewGuid()));
    }

    [SkippableFact]
    public async Task Entities_Entity_Finds_AnEntityWhoseIdentityClassNamesAMember()
    {
        var memory = new PostgresMemory(
            $"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            new EntityBlueprint<Post>(new PostIdentity())
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();

        Assert.True(
            (
                await memory.Entities<Post>()
                    .Entity(post.PostId)
            ).Match(stored => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Recall_Projection_AnswersThroughAWarpOfItsDocumentStore_AsTheFirstThingAskedAndAfter()
    {
        var authors = new List<Guid>();
        var author = Guid.NewGuid();
        var memory = new PostgresMemory(
            $"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            documents =>
                new EmptyWarps()
                    .With(
                        new DocumentPostCountWarp(documents, authors)
                    ),
            new EntityBlueprint<Post>(
                post => post.PostId,
                new EntityIndexes<Post>(post => post.AuthorId)
            )
        );
        var before = await memory.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "hello", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            (0, 1, 2),
            (
                before,
                await memory.Recall()
                    .Projection(
                        new PostCountQuery(author)
                    ),
                authors.Count
            )
        );
    }

    [SkippableFact]
    public async Task Entities_Entity_Answers_ThroughTheAddedStore_OfAMemoryOfAConnectionString()
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var memory = new PostgresMemory(
            $"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            _ => new EmptyWarps(),
            new EmptyChangeStagingStores<IDocumentSession>()
                .With(session =>
                    new IdNotingStore<Post>(
                        new PostgresStore<Post>(session, new PostIdentity()),
                        askedIds
                    )
                ),
            new EntityBlueprint<Post>(new PostIdentity())
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            ("hello", true),
            (
                await memory.Entities<Post>()
                    .Entity(post.PostId)
                    .Match(found => found.Content, _ => string.Empty),
                askedIds.Any(ids => ids.Contains(post.PostId))
            )
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Throws_WhereTheDocumentStoreNamesNoIdMember()
    {
        var connection = RequiredConnection();
        var branch = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new EntityBlueprint<Post>(post => post.PostId)
        ).NewBranch();

        Assert.Contains(
            "Post under no member, and its identity names PostId",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                    {
                        await branch.Save(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UtcNow)
                        );
                        await branch.Commit();
                    }
                )
            ).Message
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Throws_WhereTheDocumentStoreNamesAnotherIdMember()
    {
        var connection = RequiredConnection();
        var branch = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<Post>()
                    .Identity(post => post.AuthorId);
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new EntityBlueprint<Post>(post => post.PostId)
        ).NewBranch();

        Assert.Contains(
            "Post under AuthorId, and its identity names PostId",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                    {
                        await branch.Save(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UtcNow)
                        );
                        await branch.Commit();
                    }
                )
            ).Message
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_IndexesTheMembers_WhereTheBlueprintNamesThem()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var branch = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<User>(user => user.UserId),
            new EntityBlueprint<Post>(
                post => post.PostId,
                new EntityIndexes<Post>(
                    post => post.AuthorId,
                    post => new { post.AuthorId, post.CreatedAt }
                )
            )
        ).NewBranch();
        await branch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UtcNow)
        );
        await branch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var command = database.CreateCommand(
            $"select count(*) from pg_indexes where schemaname = '{schema}' and indexdef like '%member_author_id%'"
        );

        Assert.Equal(2L, await command.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Entities_Matching_ReadsTheIndex_ForAConditionOnAnIndexedMember()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var branch = IndexedMemory(connection, schema)
            .NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Contains(
            "Index Scan",
            await Plan(
                connection,
                schema,
                Guid.NewGuid()
            )
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_LetsPostgresCountByTheIndexAlone_ForAnIndexedMember()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var author = Guid.NewGuid();
        var branch = IndexedMemory(connection, schema)
            .NewBranch();
        foreach (var index in Enumerable.Range(0, 100))
            await branch.Save(
                new Post(Guid.NewGuid(), author, $"post-{index}", index, DateTime.UnixEpoch)
            );
        await branch.Commit();

        Assert.Contains(
            "Index Only Scan",
            await Explained(
                connection,
                new NpgsqlCommand($"select count(*) from {schema}.mt_doc_post_ab04df70 where member_author_id = '{author}'")
            )
        );
    }

    [SkippableFact]
    public async Task Entities_Matching_FindsThePostsOfATable_WhoseIndexReadTheDocument()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var author = Guid.NewGuid();
        using (var documents = DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            options.Schema.For<Post>()
                .DocumentAlias("post_ab04df70")
                .Identity(post => post.PostId)
                .Index(post => post.AuthorId);
        }))
        {
            await using var session = documents.LightweightSession();
            session.Store(
                new Post(Guid.NewGuid(), author, "hello", 0, DateTime.UnixEpoch)
            );
            await session.SaveChangesAsync();
        }

        Assert.Equal(
            1,
            await IndexedMemory(connection, schema)
                .Entities<Post>()
                .Matching(post => post.AuthorId == author)
                .CountAsync()
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Commits_WhereTheNamesOfTheEntityAreTooLongForPostgres()
    {
        var backend = new PostgresTheoryMemory(RequiredConnection());
        var blueprint = new EntityBlueprint<InternationalTelecommunicationInfrastructureQuestionnaire>(
            questionnaire => questionnaire.QuestionnaireId,
            new EntityIndexes<InternationalTelecommunicationInfrastructureQuestionnaire>(
                questionnaire => new { questionnaire.ResponsibleDepartmentId, questionnaire.AnsweringDepartmentId },
                questionnaire => new { questionnaire.ResponsibleDepartmentId, questionnaire.QuestionnaireId }
            )
        );
        // The second memory finds the table and the indexes that the first one made.
        foreach (var memory in new[] { blueprint.In(backend), blueprint.In(backend) })
            await memory.CommitOrThrow(branch =>
                branch.Save(
                    new InternationalTelecommunicationInfrastructureQuestionnaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())
                )
            );

        Assert.Equal(
            2,
            await blueprint.In(backend)
                .Entities<InternationalTelecommunicationInfrastructureQuestionnaire>()
                .All()
                .CountAsync()
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_WritesToMartensDefaultSchema()
    {
        var connection = RequiredConnection();
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                new EntityBlueprint<User>(user => user.UserId),
                new EntityBlueprint<Post>(post => post.PostId)
            )
        ).NewBranch();
        await branch.Save(ada);
        await branch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var command = database.CreateCommand(
            $"select count(*) from public.mt_doc_user_8e03d6be where id = '{ada.UserId}'"
        );

        Assert.Equal(1L, await command.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Entities_Entity_Finds_WhatAnotherMemorySaved_AsTheFirstThingAsked()
    {
        var backend = new PostgresTheoryMemory(RequiredConnection());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seedingBranch = new EntityBlueprint<Post>(each => each.PostId)
            .In(backend)
            .NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();

        Assert.True(
            (
                await new EntityBlueprint<Post>(each => each.PostId)
                    .In(backend)
                    .Entities<Post>()
                    .Entity(post.PostId)
            ).Match(post => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Entities_Matching_ReadsThePrimaryKey_ForAConditionOnTheIdMember()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1",
                schema,
                new EntityBlueprint<Post>(post => post.PostId)
            )
        );
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(id, Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        // The document now names another id than its row, so only a search of the row's key finds it.
        await using var command = database.CreateCommand(
            $"update {schema}.mt_doc_post_ab04df70 set data = jsonb_set(data, '{{PostId}}', to_jsonb(gen_random_uuid()))"
        );
        await command.ExecuteNonQueryAsync();

        Assert.True(
            await memory.Entities<Post>()
                .Matching(post => post.PostId == id)
                .AnyAsync()
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Removes_AsTheFirstThingAskedOfAMemory()
    {
        var backend = new PostgresTheoryMemory(RequiredConnection());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seedingBranch = new EntityBlueprint<Post>(each => each.PostId)
            .In(backend)
            .NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var memory = new EntityBlueprint<Post>(each => each.PostId)
            .In(backend);
        var removingBranch = memory.NewBranch();
        await removingBranch.Delete<Post>(post.PostId);
        await removingBranch.Commit();

        Assert.True(
            (
                await memory.Entities<Post>()
                    .Entity(post.PostId)
            ).Match(_ => false, notFound => true)
        );
    }

    [SkippableFact]
    public async Task Entities_Entity_Answers_WhenManyReadsAreTheFirstThingAsked()
    {
        var backend = new PostgresTheoryMemory(RequiredConnection());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var seedingBranch = new EntityBlueprint<Post>(each => each.PostId)
            .In(backend)
            .NewBranch();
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
                        await memory.Entities<Post>()
                            .Entity(post.PostId)
                    ).Match(_ => 1, _ => 0);
                })).ToList();
            gate.SetResult();
            count += (await Task.WhenAll(reads))
                .Sum();
        }

        Assert.Equal(40, count);
    }

    [SkippableFact]
    public async Task Branch_Commit_WaitsForItsTurn_WhereThePoolIsTaken()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{connection};Maximum Pool Size=2;Timeout=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
                schema,
                new EntityBlueprint<User>(user => user.UserId)
            )
        );
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seedingBranch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var command = database.CreateCommand(
            $"create function {schema}.slowed() returns trigger language plpgsql as "
            + "$$ begin perform pg_sleep(0.8); return new; end $$; "
            + $"create trigger slowed before insert on {schema}.mt_doc_user_8e03d6be "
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
                            var branch = memory.NewBranch();
                            await branch.Save(
                                new User(Guid.NewGuid(), $"user-{index}")
                            );
                            return await branch.Commit();
                        })
                )
            ).Count(outcome => outcome.Match(committed => true, _ => false))
        );
    }

    [SkippableTheory]
    [InlineData("", true)]
    [InlineData("Max Auto Prepare=0;", false)]
    public async Task Branch_Commit_PreparesStatements_UnlessTheConnectionStringSaysOtherwise(
        string setting, bool prepared
    )
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{connection};{setting}Maximum Pool Size=1;Connection Idle Lifetime=1;Connection Pruning Interval=1",
                schema,
                new EntityBlueprint<User>(user => user.UserId)
            )
        );
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seedingBranch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var command = database.CreateCommand(
            $"create table {schema}.prepared (statements bigint); "
            + $"create function {schema}.counted() returns trigger language plpgsql as "
            + $"$$ begin insert into {schema}.prepared select count(*) from pg_prepared_statements; return new; end $$; "
            + $"create trigger counted before insert on {schema}.mt_doc_user_8e03d6be "
            + $"for each row execute function {schema}.counted()"
        );
        await command.ExecuteNonQueryAsync();
        foreach (var index in Enumerable.Range(0, 12))
        {
            var branch = memory.NewBranch();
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
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{RequiredConnection()};Timeout=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
                $"apia_{Guid.NewGuid():N}",
                new EntityBlueprint<User>(user => user.UserId)
            )
        );
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "seed")
        );
        await seedingBranch.Commit();
        var streams = Enumerable.Range(0, 20)
            .Select(_ =>
                memory.Entities<User>()
                    .All()
                    .GetAsyncEnumerator()
            ).ToList();
        foreach (var stream in streams)
            await stream.MoveNextAsync();
        var exception = await Record.ExceptionAsync(() =>
            memory.Entities<User>()
                .Entity(Guid.NewGuid())
        );
        foreach (var stream in streams)
            await stream.DisposeAsync();

        Assert.IsType<NpgsqlException>(exception);
    }

    [SkippableFact]
    public async Task Branch_Commit_RunsThroughTheTurnItWasGiven()
    {
        var connection = RequiredConnection();
        var notedCounts = new List<int>();
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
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
                    notedCounts
                ),
                new ExampleBlueprint()
            )
        ).NewBranch();
        await branch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await branch.Commit();

        Assert.Single(notedCounts);
    }

    [SkippableFact]
    public async Task Branch_Commit_OpensNoMoreTransactionsAtOnce_ThanTheTurnAdmits()
    {
        var connection = RequiredConnection();
        var notedCounts = new List<int>();
        var memorizing = new DeterminismVerifyingMemory(
            new PostgresMemory(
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
                    notedCounts
                ),
                new ExampleBlueprint()
            )
        ).Memorizing();
        await Task.WhenAll(
            Enumerable.Range(0, 16)
                .Select(async index =>
                {
                    var branch = memorizing.NewBranch();
                    await branch.Save(
                        new User(Guid.NewGuid(), $"user-{index}")
                    );
                    await branch.Commit();
                })
        );

        Assert.Equal(2, notedCounts.Max());
    }

    [SkippableFact]
    public async Task Branch_Commit_CreatesTheTablesItNeeds_WhenTheTurnIsAsWideAsThePool()
    {
        var connection = RequiredConnection();
        var memorizing = new DeterminismVerifyingMemory(
            new PostgresMemory(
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
        ).Memorizing();

        Assert.Equal(
            16,
            (
                await Task.WhenAll(
                    Enumerable.Range(0, 16)
                        .Select(async index =>
                        {
                            var branch = memorizing.NewBranch();
                            await branch.Save(
                                new User(Guid.NewGuid(), $"user-{index}")
                            );
                            return await branch.Commit();
                        })
                )
            ).Count(outcome => outcome.Match(committed => true, _ => false))
        );
    }

    [SkippableFact]
    public async Task Recall_Projection_AsksTheQueryOnce()
    {
        var askings = new List<int>();

        await new PostgresMemory(
            $"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            new ExampleBlueprint()
        ).Recall()
            .Projection(
                new TimesAskedQuery(askings)
            );

        Assert.Equal([1], askings);
    }

    [SkippableFact]
    public async Task Branch_Commit_IsStale_WhenAPostWasStoredThatAWarpCountsByAStatement()
    {
        var author = Guid.NewGuid();
        var memorizing = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
                $"apia_{Guid.NewGuid():N}",
                documents =>
                    new EmptyWarps()
                        .With(
                            new StatementPostCountWarp(documents)
                        ),
                new EntityBlueprint<Post>(post => post.PostId)
            )
        ).Memorizing();
        var firstBranch = memorizing.NewBranch();
        await firstBranch.Save(
            new Post(Guid.NewGuid(), author, "the first", 0, DateTime.UtcNow)
        );
        await firstBranch.Commit();
        var countingBranch = memorizing.NewBranch();
        await countingBranch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        var postingBranch = memorizing.NewBranch();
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
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var store = DocumentStore.For(options =>
        {
            options.Connection($"{connection};Maximum Pool Size=1;Max Auto Prepare=32;Auto Prepare Min Usages=2");
            options.DatabaseSchemaName = schema;
            options.Schema.For<User>()
                .Identity(user => user.UserId);
        });
        var memorizing = new PostgresMemory(
            store,
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new ExampleBlueprint()
        ).Memorizing();
        var formerUser = new User(Guid.NewGuid(), "former");
        var leavingUser = new User(Guid.NewGuid(), "leaving");
        var refusedUser = new User(Guid.NewGuid(), "refused");
        var seedingBranch = memorizing.NewBranch();
        foreach (var user in new[] { formerUser, leavingUser, refusedUser })
            await seedingBranch.Save(user);
        await seedingBranch.Commit();
        // The second deletion is the one Npgsql prepares.
        var warmingBranch = memorizing.NewBranch();
        await warmingBranch.Delete<User>(formerUser.UserId);
        await warmingBranch.Commit();
        var branch = memorizing.NewBranch();
        await branch.Entities<User>()
            .Entity(leavingUser.UserId);
        await branch.Entities<User>()
            .Entity(refusedUser.UserId);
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
                .Match(committed => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Entities_Entity_AnswersFromTheRecallDocuments()
    {
        var connection = RequiredConnection();
        var recallDocuments = FreshSchemaDocuments(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        await Commit(
            new PostgresMemory(recallDocuments, new EmptyWarps(), Guard(), new ExampleBlueprint()),
            post
        );

        Assert.True(
            await new PostgresMemory(
                recallDocuments,
                FreshSchemaDocuments(connection),
                new EmptyWarps(),
                Guard(),
                new ExampleBlueprint()
            ).Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_ReachesTheMemorizingDocumentsAlone()
    {
        var connection = RequiredConnection();
        var recallDocuments = FreshSchemaDocuments(connection);
        var memorizingDocuments = FreshSchemaDocuments(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        await Commit(
            new PostgresMemory(recallDocuments, memorizingDocuments, new EmptyWarps(), Guard(), new ExampleBlueprint()),
            post
        );
        var memorizingHolds = await Holds(memorizingDocuments, post);

        Assert.Equal(
            (true, false),
            (memorizingHolds, await Holds(recallDocuments, post))
        );
    }

    [SkippableFact]
    public async Task Branch_Entities_ReadTheMemorizingDocuments()
    {
        var connection = RequiredConnection();
        var memorizingDocuments = FreshSchemaDocuments(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        await Commit(
            new PostgresMemory(memorizingDocuments, new EmptyWarps(), Guard(), new ExampleBlueprint()),
            post
        );

        Assert.True(
            await new PostgresMemory(
                FreshSchemaDocuments(connection),
                memorizingDocuments,
                new EmptyWarps(),
                Guard(),
                new ExampleBlueprint()
            ).NewBranch()
                .Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Entities_Entity_FindsNothing_ThroughRecallDocumentsThatOnlyRead_BeforeAnyTableStands()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";

        Assert.True(
            await new PostgresMemory(
                Documents(
                    new NpgsqlConnectionStringBuilder(connection)
                    {
                        Options = "-c default_transaction_read_only=on"
                    }.ConnectionString,
                    schema
                ),
                Documents(connection, schema),
                new EmptyWarps(),
                Guard(),
                new ExampleBlueprint()
            ).Entities<Post>()
                .Entity(Guid.NewGuid())
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableFact]
    public async Task Branch_Entities_FindWhatTheBranchStaged_WhereTheRecallHasDocumentsOfItsOwn()
    {
        var connection = RequiredConnection();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var branch = new PostgresMemory(
            FreshSchemaDocuments(connection),
            FreshSchemaDocuments(connection),
            new EmptyWarps(),
            Guard(),
            new ExampleBlueprint()
        ).NewBranch();
        await branch.Save(post);

        Assert.True(
            await branch.Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => true, _ => false)
        );
    }

    /// <summary>The connection string the environment names, which skips the test where it names none.</summary>
    private static string RequiredConnection()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        return connection;
    }

    /// <summary>A Marten store over a fresh schema of the database, keeping posts under their ids.</summary>
    private static IDocumentStore FreshSchemaDocuments(string connection) =>
        Documents(connection, $"apia_{Guid.NewGuid():N}");

    /// <summary>A Marten store over the schema of the database, keeping posts under their ids.</summary>
    private static IDocumentStore Documents(string connection, string schema) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = schema;
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
        });

    /// <summary>A guard that admits four commits at once.</summary>
    private static IGuard Guard() =>
        new ProcessGuard(
            new SemaphoreSlim(4, 4)
        );

    /// <summary>Commits the post through a new branch of the memory.</summary>
    private static async Task Commit(IMemory memory, Post post)
    {
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();
    }

    /// <summary>Whether a memory over the Marten store finds the post.</summary>
    private static async Task<bool> Holds(IDocumentStore documents, Post post) => await
        new PostgresMemory(documents, new EmptyWarps(), Guard(), new ExampleBlueprint())
            .Entities<Post>()
            .Entity(post.PostId)
            .Match(_ => true, _ => false);

    /// <summary>A memory in the schema whose blueprint names an index of posts by author.</summary>
    private static IMemory IndexedMemory(string connection, string schema) =>
        new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<Post>(
                post => post.PostId,
                new EntityIndexes<Post>(post => post.AuthorId)
            )
        );

    /// <summary>The plan of Postgres for the posts of the author, as a memory with an index by author asks for them.</summary>
    private static async Task<string> Plan(string connection, string schema, Guid authorId)
    {
        using var documents = DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            options.AutoCreateSchemaObjects = AutoCreate.None;
            options.Schema.For<Post>()
                .DocumentAlias("post_ab04df70")
                .Identity(post => post.PostId);
            options.Policies.ForAllDocuments(mapping =>
            {
                // Marten asks the policy for documents of its own as well.
                if (mapping.DocumentType == typeof(Post))
                    mapping.DuplicateField(nameof(Post.AuthorId))
                        .ColumnName = "member_author_id";
            });
        });
        await using var session = documents.QuerySession();
        return await Explained(
            connection,
            session.Query<Post>()
                .Where(post => post.AuthorId == authorId)
                .ToCommand()
        );
    }

    /// <summary>The plan of Postgres for the statement, with a scan of the whole table ruled out where another way is open.</summary>
    private static async Task<string> Explained(string connection, NpgsqlCommand statement)
    {
        await using var database = NpgsqlDataSource.Create(connection);
        await using var opened = await database.OpenConnectionAsync();
        await using (var scanRuling = new NpgsqlCommand("set enable_seqscan = off; set enable_bitmapscan = off", opened))
            await scanRuling.ExecuteNonQueryAsync();
        await using var explaining = new NpgsqlCommand($"explain {statement.CommandText}", opened);
        foreach (NpgsqlParameter parameter in statement.Parameters)
            explaining.Parameters.Add(parameter.Clone());
        var lines = new List<string>();
        await using (var reader = await explaining.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                lines.Add(
                    reader.GetString(0)
                );
        return string.Join("\n", lines);
    }

    /// <summary>A memory in the schema whose posts are seldom written.</summary>
    private static IMemory SeldomWrittenPostMemory(string connection, string schema) =>
        new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<Post>(post => post.PostId)
                .SeldomWritten()
        );
}
