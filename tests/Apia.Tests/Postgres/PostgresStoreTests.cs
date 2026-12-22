using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Marten.Linq.SoftDeletes;
using Marten.Services;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>How a Postgres store writes many entities and streams what it reads, on a real database.</summary>
public sealed class PostgresStoreTests
{
    [SkippableFact]
    public async Task Commit_OfAPost_ReadsNoRowBack()
    {
        var statements = new List<string>();
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Logger(
                    new StatementNotingLogger(statements)
                )
        );
        await new ExamplePostgresMemory(documents)
            .CommitOrThrow(branch =>
                branch.Save(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch)
                )
            );

        Assert.DoesNotContain(statements, statement => statement.StartsWith("select") && statement.Contains("mt_upsert_post("));
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_ShowsAListenerEachPostOfATenant(int savedCount)
    {
        var noted = new List<object>();
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
            {
                options.Schema.For<Post>()
                    .MultiTenanted();
                options.Listeners.Add(
                    new SaveNotingListener(noted)
                );
            }
        );
        await using var session = documents.LightweightSession("tenant");
        await new PostgresStore<Post>(session, new PostIdentity())
            .Write(
                Enumerable.Range(0, savedCount)
                    .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
                    .ToArray(),
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await session.SaveChangesAsync();

        Assert.Equal(savedCount, noted.Count);
    }

    [SkippableFact]
    public async Task Commit_OfAThousandPosts_UpsertsThemInOneStatement()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var statements = new List<string>();
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                    options.Logger(
                        new StatementNotingLogger(statements)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var warmingBranch = memory.NewBranch();
        await warmingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "warming", 0, DateTime.UnixEpoch)
        );
        await warmingBranch.Commit();
        var branch = memory.NewBranch();
        foreach (var index in Enumerable.Range(0, 1000))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
        statements.Clear();
        await branch.Commit();

        Assert.Single(statements, statement => statement.Contains("mt_doc_post (") && statement.Contains("insert into"));
    }

    [SkippableFact]
    public async Task Commit_OfAThousandPosts_UpsertsThemInOneStatement_WhereAMemberHasAColumn()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var statements = new List<string>();
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId)
                        .Duplicate(post => post.AuthorId);
                    options.Logger(
                        new StatementNotingLogger(statements)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var warmingBranch = memory.NewBranch();
        await warmingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "warming", 0, DateTime.UnixEpoch)
        );
        await warmingBranch.Commit();
        var branch = memory.NewBranch();
        foreach (var index in Enumerable.Range(0, 1000))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
        statements.Clear();
        await branch.Commit();

        Assert.Single(statements, statement => statement.Contains("mt_doc_post (") && statement.Contains("insert into"));
    }

    [SkippableFact]
    public async Task Write_OfAThousandPosts_ScansTheTableForNone_WhenItWasAnalysedSmall()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        using var documents = DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = schema;
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
        });
        await using (var seeding = documents.LightweightSession())
        {
            seeding.Store(
                Enumerable.Range(0, 100)
                    .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"seed-{index}", index, DateTime.UnixEpoch))
                    .ToArray()
            );
            await seeding.SaveChangesAsync();
        }
        await using var database = documents.Storage.Database.CreateConnection();
        await database.OpenAsync();
        await using (var command = new NpgsqlCommand($"analyze {schema}.mt_doc_post", database))
            await command.ExecuteNonQueryAsync();
        await using var transaction = await database.BeginTransactionAsync();
        await using var session = documents.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        await using var scans = new NpgsqlCommand(
            $"select seq_scan from pg_stat_xact_user_tables where schemaname = '{schema}' and relname = 'mt_doc_post'",
            database
        );
        var before = await scans.ExecuteScalarAsync();
        await new PostgresStore<Post>(session, new PostIdentity())
            .Write(
                Enumerable.Range(0, 1000)
                    .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
                    .ToArray(),
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await session.SaveChangesAsync();

        Assert.Equal(before, await scans.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Write_OfAThousandPosts_ScansTheTableForNone_WhenItsConnectionHasScannedItBefore()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        using var documents = DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = schema;
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
        });
        await using (var seeding = documents.LightweightSession())
        {
            seeding.Store(
                Enumerable.Range(0, 100)
                    .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"seed-{index}", index, DateTime.UnixEpoch))
                    .ToArray()
            );
            await seeding.SaveChangesAsync();
        }
        await using var database = documents.Storage.Database.CreateConnection();
        await database.OpenAsync();
        await using (var command = new NpgsqlCommand($"analyze {schema}.mt_doc_post", database))
            await command.ExecuteNonQueryAsync();
        await using var transaction = await database.BeginTransactionAsync();
        await using var session = documents.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        // Ten saves are enough for the connection to keep the plan of a statement.
        await new PostgresStore<Post>(session, new PostIdentity())
            .Write(
                Enumerable.Range(0, 10)
                    .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"warm-{index}", index, DateTime.UnixEpoch))
                    .ToArray(),
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await session.SaveChangesAsync();
        await using var scans = new NpgsqlCommand(
            $"select seq_scan from pg_stat_xact_user_tables where schemaname = '{schema}' and relname = 'mt_doc_post'",
            database
        );
        var before = await scans.ExecuteScalarAsync();
        await new PostgresStore<Post>(session, new PostIdentity())
            .Write(
                Enumerable.Range(0, 1000)
                    .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
                    .ToArray(),
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await session.SaveChangesAsync();

        Assert.Equal(before, await scans.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Write_OfAThousandPosts_ScansTheTableForNone_WhenTheSessionStoresThemOneByOne()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        using var documents = DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = schema;
            options.Schema.For<Post>()
                .Identity(post => post.PostId)
                .Duplicate(post => post.CreatedAt);
        });
        await using (var seeding = documents.LightweightSession())
        {
            seeding.Store(
                Enumerable.Range(0, 100)
                    .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"seed-{index}", index, new DateTime(2026, 1, 1)))
                    .ToArray()
            );
            await seeding.SaveChangesAsync();
        }
        await using var database = documents.Storage.Database.CreateConnection();
        await database.OpenAsync();
        await using (var command = new NpgsqlCommand($"analyze {schema}.mt_doc_post", database))
            await command.ExecuteNonQueryAsync();
        await using var transaction = await database.BeginTransactionAsync();
        await using var session = documents.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        await using var scans = new NpgsqlCommand(
            $"select seq_scan from pg_stat_xact_user_tables where schemaname = '{schema}' and relname = 'mt_doc_post'",
            database
        );
        var before = await scans.ExecuteScalarAsync();
        await new PostgresStore<Post>(session, new PostIdentity())
            .Write(
                Enumerable.Range(0, 1000)
                    .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, new DateTime(2026, 1, 1)))
                    .ToArray(),
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await session.SaveChangesAsync();

        Assert.Equal(before, await scans.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Commit_OfFifteenHundredPosts_Throws_WhenTheDatabaseRefusesOneOfTheSecondThousand()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = schema;
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var warmingBranch = memory.NewBranch();
        await warmingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "warming", 0, DateTime.UnixEpoch)
        );
        await warmingBranch.Commit();
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        await using (var command = new NpgsqlCommand(
                         $"alter table {schema}.mt_doc_post add check ((data ->> 'LikeCount')::int < 1200)",
                         database
        )
        )
            await command.ExecuteNonQueryAsync();
        var branch = memory.NewBranch();
        foreach (var index in Enumerable.Range(0, 1500))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );

        await Assert.ThrowsAnyAsync<Exception>(() => branch.Commit());
    }

    [SkippableFact]
    public async Task Commit_OfManyPosts_NamesTheirClassAsMartenDoes()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var branch = new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = schema;
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        ).NewBranch();
        foreach (var index in Enumerable.Range(0, 100))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
        await branch.Commit();
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        await using var query = new NpgsqlCommand(
            $"select distinct mt_dotnet_type from {schema}.mt_doc_post", database
        );
        var names = new List<string>();
        await using var rows = await query.ExecuteReaderAsync();
        while (await rows.ReadAsync())
            names.Add(
                rows.GetString(0)
            );

        Assert.Equal(new[] { typeof(Post).FullName }, names);
    }

    [SkippableFact]
    public async Task All_HandsOutItsFirstEntity_BeforeReadingTheLast()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var readEntities = new List<Type>();
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                    options.Serializer(
                        new ReadNotingSerializer(options.Serializer(), readEntities)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var branch = memory.NewBranch();
        foreach (var index in Enumerable.Range(0, 200))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
        await branch.Commit();
        readEntities.Clear();
        await using var posts = memory.Entities<Post>()
            .All()
            .GetAsyncEnumerator();
        await posts.MoveNextAsync();

        Assert.Single(readEntities);
    }

    [SkippableFact]
    public async Task Matching_HandsOutItsFirstEntity_BeforeReadingTheLast()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var readEntities = new List<Type>();
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                    options.Serializer(
                        new ReadNotingSerializer(options.Serializer(), readEntities)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var branch = memory.NewBranch();
        foreach (var index in Enumerable.Range(0, 200))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
        await branch.Commit();
        readEntities.Clear();
        await using var posts = memory.Entities<Post>()
            .Matching(post => post.LikeCount >= 0)
            .GetAsyncEnumerator();
        await posts.MoveNextAsync();

        Assert.Single(readEntities);
    }

    [SkippableFact]
    public async Task Commit_OfAThousandRemovals_DeletesThemInOneStatement()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var statements = new List<string>();
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                    options.Logger(
                        new StatementNotingLogger(statements)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var posts = Enumerable.Range(0, 1000)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memory.NewBranch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var removingBranch = memory.NewBranch();
        foreach (var post in posts)
            await removingBranch.Delete<Post>(post.PostId);
        statements.Clear();
        await removingBranch.Commit();

        Assert.Single(statements, statement => statement.StartsWith("delete from"));
    }

    [SkippableFact]
    public async Task Write_KeepsTheDocumentOfASiblingSubclass_WhenARemovalNamesItsId()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        using var documents = DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
            options.Schema.For<Medium>()
                .Identity(medium => medium.MediumId)
                .AddSubClass<Photo>()
                .AddSubClass<Clip>();
        });
        var clip = new Clip(Guid.NewGuid());
        await using (var seeding = documents.LightweightSession())
        {
            seeding.Store(clip);
            await seeding.SaveChangesAsync();
        }
        await using var session = documents.LightweightSession();
        await new PostgresStore<Photo>(session, new PhotoIdentity())
            .Write(
                [],
                [clip.MediumId],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await session.SaveChangesAsync();

        Assert.Equal(
            1,
            await session.Query<Clip>()
                .CountAsync()
        );
    }

    [SkippableFact]
    public async Task Write_RemovesTheDocumentsOfItsTenantAlone_WhenItRemovesMany()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        using var documents = DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
            options.Schema.For<Comment>()
                .Identity(comment => comment.CommentId)
                .MultiTenanted();
        });
        var comments = Enumerable.Range(0, 100)
            .Select(index => new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), $"comment-{index}", DateTime.UnixEpoch))
            .ToArray();
        await using var removing = documents.LightweightSession("removing");
        await using var session = documents.LightweightSession("keeping");
        removing.Store(comments);
        await removing.SaveChangesAsync();
        session.Store(comments);
        await session.SaveChangesAsync();
        await new PostgresStore<Comment>(removing, new CommentIdentity())
            .Write(
                [],
                comments.Select(comment => comment.CommentId)
                    .ToList(),
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await removing.SaveChangesAsync();

        Assert.Equal(
            (0, 100),
            (await removing.Query<Comment>()
                .CountAsync(), await session.Query<Comment>()
                    .CountAsync()
            )
        );
    }

    [SkippableFact]
    public async Task Write_MarksTheRowsDeleted_WhenItRemovesManySoftDeletedEntities()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        using var documents = DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
            options.Schema.For<Comment>()
                .Identity(comment => comment.CommentId)
                .SoftDeleted();
        });
        var comments = Enumerable.Range(0, 100)
            .Select(index => new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), $"comment-{index}", DateTime.UnixEpoch))
            .ToArray();
        await using var session = documents.LightweightSession();
        session.Store(comments);
        await session.SaveChangesAsync();
        await new PostgresStore<Comment>(session, new CommentIdentity())
            .Write(
                [],
                comments.Select(comment => comment.CommentId)
                    .ToList(),
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await session.SaveChangesAsync();

        Assert.Equal(
            100,
            await session.Query<Comment>()
                .Where(comment => comment.IsDeleted())
                .CountAsync()
        );
    }

    [SkippableFact]
    public async Task Commit_NamesAMovedPost_BehindManySavedComments()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Comment>()
                    .Identity(comment => comment.CommentId)
        );
        var memory = new ExamplePostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        foreach (var index in Enumerable.Range(0, 100))
            await branch.Save(
                new Comment(Guid.NewGuid(), post.PostId, Guid.NewGuid(), $"comment-{index}", DateTime.UnixEpoch)
            );
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await new Seed<Post>(post with { Content = "rewritten" })
            .Plant(memory);

        Assert.Equal(
            [new Changed(typeof(Post), post.PostId)],
            (await branch.Commit())
                .Match(_ => [], stale => stale.Changes)
        );
    }
}
