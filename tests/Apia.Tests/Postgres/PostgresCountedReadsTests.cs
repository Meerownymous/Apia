using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Ram;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class PostgresCountedReadsTests
{
    [SkippableFact]
    public async Task Entities_ReadsThePostsAtTheStateOfTheCount_WhenACommitLandsBetween()
    {
        var documents = new ExampleDocumentStore(new PostgresServer());
        var memory = new ExamplePostgresMemory(
            documents,
            new ExampleBlueprint(
                new RamContents(),
                [new SeldomWrittenFeature()]
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await memory.Commit(branch => branch.Save(post));

        // The count is read already, so the transaction holds its state, and the rewrite lands after it.
        async IAsyncEnumerable<Post> RewriteCommittingPosts(IStores stores)
        {
            await memory.Commit(branch => branch.Save(post with { Content = "second" }));
            await foreach (var stored in
                stores.Store<Post>()
                    .All()
            )
                yield return stored;
        }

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
            ).Entities<Post>((_, stores) => RewriteCommittingPosts(stores))
                .Select(stored => stored.Content)
                .SingleAsync()
        );
    }
}
