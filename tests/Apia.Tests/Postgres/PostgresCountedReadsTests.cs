using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Postgres;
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
                new BlobFeature(),
                [new SeldomWrittenFeature()]
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await memory.CommitOrThrow(branch => branch.Save(post));

        async IAsyncEnumerable<Post> RewriteCommittingPosts(IStore<Post> store)
        {
            // The count is already read, so the transaction keeps its state, and the new commit comes after it.
            await memory.CommitOrThrow(branch => branch.Save(post with { Content = "second" }));
            await foreach (var stored in
                store.All()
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
            ).Entities<Post>((_, store) => RewriteCommittingPosts(store))
                .Select(stored => stored.Content)
                .SingleAsync()
        );
    }
}
