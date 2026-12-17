using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class PostgresCountedReadsTests
{
    [SkippableFact]
    public async Task Entities_ReadsThePostsAtTheStateOfTheCount_WhenACommitLandsBetween()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var documents = Documents(connection);
        var memory = new PostgresMemory(
            documents,
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(4, 4)
            ),
            new ExampleBlueprint(
                new RamContents(),
                [new SeldomWrittenFeature()]
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await memory.Commit(branch => branch.Save(post));

        Assert.Equal(
            "first",
            await new PostgresCountedReads(
                documents,
                session =>
                    new PostgresStores(
                        session,
                        new ExampleIdentities(),
                        new EmptyChangeStagingStores<IDocumentSession>()
                    ),
                new PostgresCountTable(documents)
            ).Entities<Post>((_, stores) => RewriteCommittingPosts(memory, post, stores))
                .Select(stored => stored.Content)
                .SingleAsync()
        );
    }

    /// <summary>A Marten store of posts in a schema of its own.</summary>
    private static IDocumentStore Documents(string connection) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
        });

    /// <summary>All posts the stores read, behind a commit that rewrites the post.</summary>
    private static async IAsyncEnumerable<Post> RewriteCommittingPosts(IMemory memory, Post post, IStores stores)
    {
        // The count is read already, so the transaction holds its state, and the rewrite lands after it.
        await memory.Commit(branch => branch.Save(post with { Content = "second" }));
        await foreach (var stored in
            stores.Store<Post>()
                .All()
        )
            yield return stored;
    }
}
