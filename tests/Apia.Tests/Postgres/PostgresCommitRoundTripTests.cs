using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>What a commit costs Postgres, counted in round trips.</summary>
public sealed class PostgresCommitRoundTripTests
{
    [SkippableFact]
    public async Task Commit_SendsAsManyCommands_AfterFiftyReadsAsAfterOne()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var counts = new List<int>();
        foreach (var readCount in new[] { 1, 50 })
        {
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
                            new RoundTripNotingLogger(statements)
                        );
                    }),
                    new EmptyWarps(),
                    new ProcessGuard(
                        new SemaphoreSlim(4, 4)
                    ),
                    new ExampleBlueprint()
                )
            );
            var posts = Enumerable.Range(0, readCount)
                .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
                .ToList();
            var seedingBranch = memory.NewBranch();
            foreach (var post in posts)
                await seedingBranch.Save(post);
            await seedingBranch.Commit();
            var branch = memory.NewBranch();
            foreach (var post in posts)
                await branch.Entities<Post>()
                    .Entity(post.PostId);
            await branch.Save(posts[0] with { Content = "rewritten" });
            statements.Clear();
            await branch.Commit();
            counts.Add(statements.Count);
        }

        Assert.Equal(counts[0], counts[1]);
    }

    [SkippableFact]
    public async Task Commit_SendsOneBatch_AfterARead()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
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
                        new RoundTripNotingLogger(statements)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await branch.Save(post with { Content = "rewritten" });
        statements.Clear();
        await branch.Commit();

        Assert.Equal(new[] { "batch of 8" }, statements);
    }

    [SkippableFact]
    public async Task Commit_SendsOneBatch_WritingTwoDifferentEntitiesItDidNotRead()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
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
                    options.Schema.For<Comment>()
                        .Identity(comment => comment.CommentId);
                    options.Logger(
                        new RoundTripNotingLogger(statements)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Save(
            new Comment(Guid.NewGuid(), post.PostId, post.AuthorId, "first", DateTime.UnixEpoch)
        );
        await seedingBranch.Commit();
        var branch = memory.NewBranch();
        await branch.Save(post with { Content = "rewritten" });
        await branch.Save(
            new Comment(Guid.NewGuid(), post.PostId, post.AuthorId, "second", DateTime.UnixEpoch)
        );
        statements.Clear();
        await branch.Commit();

        Assert.Equal(new[] { "batch of 10" }, statements);
    }

    [SkippableFact]
    public async Task Commit_SendsOneBatch_AfterReadingTwoDifferentEntities()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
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
                    options.Schema.For<Comment>()
                        .Identity(comment => comment.CommentId);
                    options.Logger(
                        new RoundTripNotingLogger(statements)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var comment = new Comment(Guid.NewGuid(), post.PostId, post.AuthorId, "first", DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Save(comment);
        await seedingBranch.Commit();
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await branch.Entities<Comment>()
            .Entity(comment.CommentId);
        await branch.Save(post with { Content = "rewritten" });
        await branch.Save(comment with { Text = "rewritten" });
        statements.Clear();
        await branch.Commit();

        Assert.Equal(new[] { "batch of 12" }, statements);
    }

    [SkippableFact]
    public async Task Commit_SendsOneBatch_WhenAReadMoved()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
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
                        new RoundTripNotingLogger(statements)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(post with { Content = "meddled" });
        await meddlingBranch.Commit();
        await branch.Save(post with { Content = "rewritten" });
        statements.Clear();
        await branch.Commit();

        // Marten logs the refusal of the batch as a command without text.
        Assert.Equal(new[] { "batch of 8", "" }, statements);
    }

    [SkippableFact]
    public async Task Commit_SendsItsBatchOnce_WhenPostgresFailsIt()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var statements = new List<string>();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.DatabaseSchemaName = schema;
                options.Schema.For<Post>()
                    .Identity(post => post.PostId);
                options.Logger(
                    new RoundTripNotingLogger(statements)
                );
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(4, 4)
            ),
            new ExampleBlueprint()
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var trigger = database.CreateCommand(
            $"create function {schema}.refuse() returns trigger language plpgsql as "
            + "$$ begin raise exception 'refused'; end $$; "
            + $"create trigger refuse before update on {schema}.mt_doc_post for each row execute function {schema}.refuse()"
        );
        await trigger.ExecuteNonQueryAsync();
        var branch = memory.NewBranch();
        await branch.Save(post with { Content = "rewritten" });
        statements.Clear();
        await Record.ExceptionAsync(() => branch.Commit());

        Assert.Single(statements, statement => statement.StartsWith("batch"));
    }
}
