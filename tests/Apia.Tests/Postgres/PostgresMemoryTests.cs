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
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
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
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var reading = new SeldomWrittenPostgresMemory(connection, schema);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await reading.CommitOrThrow(branch => branch.Save(post));
        await reading.Entities<Post>()
            .All()
            .ToListAsync();
        await new SeldomWrittenPostgresMemory(connection, schema)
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
        var connection = new PostgresServer()
            .ConnectionString();
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
        var connection = new PostgresServer()
            .ConnectionString();
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
        var connection = new PostgresServer()
            .ConnectionString();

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
        var connection = new PostgresServer()
            .ConnectionString();
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
        var connection = new PostgresServer()
            .ConnectionString();
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
        var connection = new PostgresServer()
            .ConnectionString();
        var authors = new List<Guid>();
        var author = Guid.NewGuid();
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
        var connection = new PostgresServer()
            .ConnectionString();
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var branch = new IndexedPostMemory(connection, schema)
            .NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Contains(
            new AuthorPostsPlan(
                connection,
                schema,
                Guid.NewGuid()
            ),
            step => step.Contains("Index Scan")
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_LetsPostgresCountByTheIndexAlone_ForAnIndexedMember()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var author = Guid.NewGuid();
        var branch = new IndexedPostMemory(connection, schema)
            .NewBranch();
        foreach (var index in Enumerable.Range(0, 100))
            await branch.Save(
                new Post(Guid.NewGuid(), author, $"post-{index}", index, DateTime.UnixEpoch)
            );
        await branch.Commit();

        Assert.Contains(
            new StatementPlan(
                connection,
                new NpgsqlCommand($"select count(*) from {schema}.mt_doc_post_ab04df70 where member_author_id = '{author}'")
            ),
            step => step.Contains("Index Only Scan")
        );
    }

    [SkippableFact]
    public async Task Entities_Matching_FindsThePostsOfATable_WhoseIndexReadTheDocument()
    {
        var connection = new PostgresServer()
            .ConnectionString();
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
            await new IndexedPostMemory(connection, schema)
                .Entities<Post>()
                .Matching(post => post.AuthorId == author)
                .CountAsync()
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_Commits_WhereTheNamesOfTheEntityAreTooLongForPostgres()
    {
        var backend = new PostgresTheoryMemory(
            new PostgresServer()
        );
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var backend = new PostgresTheoryMemory(new PostgresServer());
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var backend = new PostgresTheoryMemory(new PostgresServer());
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
        var backend = new PostgresTheoryMemory(new PostgresServer());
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        await new InsertionDelayingTrigger(database, schema, "mt_doc_user_8e03d6be", delayMs: 800)
            .Create();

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
        var connection = new PostgresServer()
            .ConnectionString();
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

        Assert.Equal(
            prepared,
            Convert.ToInt64(
                await countCommand.ExecuteScalarAsync()
            ) > 0
        );
    }

    [SkippableFact]
    public async Task Entities_All_HoldsNoMoreConnectionsThanTheBoundedPool()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                $"{connection};Timeout=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var connection = new PostgresServer()
            .ConnectionString();
        var askings = new List<int>();

        await new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
                $"{new PostgresServer().ConnectionString()};Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
        var connection = new PostgresServer()
            .ConnectionString();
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
        var connection = new PostgresServer()
            .ConnectionString();
        var recallDocuments = new ExampleDocumentStore(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(
                new ExamplePostgresMemory(recallDocuments)
            );

        Assert.True(
            await new ExamplePostgresMemory(
                recallDocuments,
                new ExampleDocumentStore(connection)
            ).Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Branch_Commit_ReachesTheMemorizingDocumentsAlone()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var recallDocuments = new ExampleDocumentStore(connection);
        var memorizingDocuments = new ExampleDocumentStore(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(
                new ExamplePostgresMemory(recallDocuments, memorizingDocuments)
            );

        Assert.Equal(
            (true, false),
            (
                await new ExamplePostgresMemory(memorizingDocuments)
                    .Entities<Post>()
                    .Entity(post.PostId)
                    .Match(_ => true, _ => false),
                await new ExamplePostgresMemory(recallDocuments)
                    .Entities<Post>()
                    .Entity(post.PostId)
                    .Match(_ => true, _ => false)
            )
        );
    }

    [SkippableFact]
    public async Task Branch_Entities_ReadTheMemorizingDocuments()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var memorizingDocuments = new ExampleDocumentStore(connection);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(
                new ExamplePostgresMemory(memorizingDocuments)
            );

        Assert.True(
            await new ExamplePostgresMemory(
                new ExampleDocumentStore(connection),
                memorizingDocuments
            ).NewBranch()
                .Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableFact]
    public async Task Entities_Entity_FindsNothing_ThroughRecallDocumentsThatOnlyRead_BeforeAnyTableStands()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";

        Assert.True(
            await new ExamplePostgresMemory(
                new ExampleDocumentStore(
                    new NpgsqlConnectionStringBuilder(connection)
                    {
                        Options = "-c default_transaction_read_only=on"
                    }.ConnectionString,
                    schema
                ),
                new ExampleDocumentStore(connection, schema)
            ).Entities<Post>()
                .Entity(Guid.NewGuid())
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableFact]
    public async Task Branch_Entities_FindWhatTheBranchStaged_WhereTheRecallHasDocumentsOfItsOwn()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hello", 0, DateTime.UnixEpoch);
        var branch = new ExamplePostgresMemory(
            new ExampleDocumentStore(connection),
            new ExampleDocumentStore(connection)
        ).NewBranch();
        await branch.Save(post);

        Assert.True(
            await branch.Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => true, _ => false)
        );
    }
}
