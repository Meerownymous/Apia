using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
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
        var counted = new List<int>();
        foreach (var read in new[] { 1, 50 })
        {
            var executed = new List<string>();
            var memory = new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                    options.Logger(
                        new RoundTripNotingLogger(executed)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            );
            var posts = Enumerable.Range(0, read)
                .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
                .ToList();
            var seeding = memory.Branches()
                .Branch();
            foreach (var post in posts)
                await seeding.Save(post);
            await seeding.Commit();
            var branch = memory.Branches()
                .Branch();
            foreach (var post in posts)
                await branch.Entity<Post>(post.PostId);
            await branch.Save(posts[0] with { Content = "rewritten" });
            executed.Clear();
            await branch.Commit();
            counted.Add(executed.Count);
        }

        Assert.Equal(counted[0], counted[1]);
    }

    [SkippableFact]
    public async Task Commit_SendsOneBatch_AfterARead()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var executed = new List<string>();
        var memory = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<Post>()
                    .Identity(post => post.PostId);
                options.Logger(
                    new RoundTripNotingLogger(executed)
                );
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(4, 4)
            ),
            new ExampleBlueprint()
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Commit();
        var branch = memory.Branches()
            .Branch();
        await branch.Entity<Post>(post.PostId);
        await branch.Save(post with { Content = "rewritten" });
        executed.Clear();
        await branch.Commit();

        Assert.Equal(new[] { "batch of 3" }, executed);
    }

    [SkippableFact]
    public async Task Commit_SendsOneBatch_WritingTwoDifferentEntitiesItDidNotRead()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var executed = new List<string>();
        var memory = new PostgresMemory(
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
                    new RoundTripNotingLogger(executed)
                );
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(4, 4)
            ),
            new ExampleBlueprint()
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Save(
            new Comment(Guid.NewGuid(), post.PostId, post.AuthorId, "first", DateTime.UnixEpoch)
        );
        await seeding.Commit();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(post with { Content = "rewritten" });
        await branch.Save(
            new Comment(Guid.NewGuid(), post.PostId, post.AuthorId, "second", DateTime.UnixEpoch)
        );
        executed.Clear();
        await branch.Commit();

        Assert.Equal(new[] { "batch of 4" }, executed);
    }

    [SkippableFact]
    public async Task Commit_SendsOneBatch_AfterReadingTwoDifferentEntities()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var executed = new List<string>();
        var memory = new PostgresMemory(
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
                    new RoundTripNotingLogger(executed)
                );
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(4, 4)
            ),
            new ExampleBlueprint()
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var comment = new Comment(Guid.NewGuid(), post.PostId, post.AuthorId, "first", DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Save(comment);
        await seeding.Commit();
        var branch = memory.Branches()
            .Branch();
        await branch.Entity<Post>(post.PostId);
        await branch.Entity<Comment>(comment.CommentId);
        await branch.Save(post with { Content = "rewritten" });
        await branch.Save(comment with { Text = "rewritten" });
        executed.Clear();
        await branch.Commit();

        Assert.Equal(new[] { "batch of 6" }, executed);
    }

    [SkippableFact]
    public async Task Commit_SendsOneBatch_WhenAReadMoved()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var executed = new List<string>();
        var memory = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<Post>()
                    .Identity(post => post.PostId);
                options.Logger(
                    new RoundTripNotingLogger(executed)
                );
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(4, 4)
            ),
            new ExampleBlueprint()
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 1, DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Commit();
        var branch = memory.Branches()
            .Branch();
        await branch.Entity<Post>(post.PostId);
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(post with { Content = "meddled" });
        await meddling.Commit();
        await branch.Save(post with { Content = "rewritten" });
        executed.Clear();
        await branch.Commit();

        Assert.Equal(new[] { "batch of 3" }, executed);
    }
}
