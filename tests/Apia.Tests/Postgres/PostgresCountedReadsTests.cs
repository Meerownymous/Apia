using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class PostgresCountedReadsTests
{
    [SkippableFact]
    public async Task Answer_ReadsTheEntityAtTheStateOfTheCount_WhenACommitLandsBetween()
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
            new ExampleBlueprint()
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await Commit(memory, post);

        Assert.Equal(
            "first",
            await new PostgresCountedReads(
                documents,
                session =>
                    new PostgresStores(
                        session,
                        new ExampleIdentities(),
                        new EmptyChangeStagingStores<IDocumentSession>()
                    )
            ).Answer<Post, string>((_, stores) => ContentAfterRewrite(memory, post, stores))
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

    /// <summary>The content of the post the stores read after a commit rewrote it.</summary>
    private static async Task<string> ContentAfterRewrite(IMemory memory, Post post, IStores stores)
    {
        await Commit(memory, post with { Content = "second" });
        return await stores.Store<Post>()
            .Entity(post.PostId)
            .Match(stored => stored.Entity.Content, _ => "absent");
    }

    private static async Task Commit(IMemory memory, Post post)
    {
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();
    }
}
