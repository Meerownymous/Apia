using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Seeding;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>Tests of commits that wait at the same time and are written as one bundle, in a real database.</summary>
public sealed class BundlingCommitTests
{
    [SkippableFact]
    public async Task Commit_WritesTheCommitsThatWaitTogetherInOneTransaction() =>
        Assert.Equal(
            ("committed committed committed committed", "8"),
            await new GatheredBundle(
                new ExampleDocumentStore(new PostgresServer()),
                new AnyPost(),
                new AnyPost(),
                new AnyPost(),
                new AnyPost()
            ).Outcome()
        );

    [SkippableFact]
    public async Task Commit_RaisesTheCountOfPosts_OnceForEachMemberOfTheBundle()
    {
        var documents = new ExampleDocumentStore(new PostgresServer());
        var outcome = await new GatheredBundle(documents, new AnyPost(), new AnyPost())
            .Outcome();
        await using var session = documents.LightweightSession();

        // One write with two posts and their two revisions shows that both members were in one bundle.
        Assert.Equal(
            ("4", 2L),
            (
                outcome.Writes,
                await new PostgresCountTable(documents)
                    .Count<Post>(session)
            )
        );
    }

    [SkippableFact]
    public async Task Commit_AnswersStaleToTheMemberWhoseReadMoved_AndCommitsTheOthers()
    {
        var documents = new ExampleDocumentStore(new PostgresServer());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        var memory = new ExamplePostgresMemory(
            documents,
            new ExampleBlueprint(
                new BlobFeature(),
                [new SeldomWrittenFeature()]
            )
        );
        await new Seed<Post>(post)
            .Plant(memory);

        Assert.Equal(
            "committed stale committed",
            (
                await new GatheredBundle(
                    documents,
                    new AnyPost(),
                    new OutrunPost(memory, post),
                    new AnyPost()
                ).Outcome()
            ).Outcomes
        );
    }

    [SkippableFact]
    public async Task Commit_FailsTheFailingMemberAlone_AndCommitsTheOthers()
    {
        var documents = new ExampleDocumentStore(new PostgresServer());
        var poisoned = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);

        Assert.Equal(
            "committed failed committed",
            (
                await new GatheredBundle(
                    documents,
                    new PostRefusingCommit(
                        new SeldomWrittenPostCommit(documents),
                        poisoned.PostId
                    ),
                    new AnyPost(),
                    new Seed<Post>(poisoned),
                    new AnyPost()
                ).Outcome()
            ).Outcomes
        );
    }

    [SkippableFact]
    public async Task Commit_WritesTwoMembersAlone_WhereEachReadsWhatTheOtherWrites()
    {
        var documents = new ExampleDocumentStore(new PostgresServer());
        var stored = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);
        var absent = new Post(Guid.NewGuid(), Guid.NewGuid(), "absent", 0, DateTime.UnixEpoch);
        await new Seed<Post>(stored)
            .Plant(
                new ExamplePostgresMemory(
                    documents,
                    new ExampleBlueprint(
                        new BlobFeature(),
                        [new SeldomWrittenFeature()]
                    )
                )
            );

        Assert.Equal(
            ("committed stale", "2"),
            await new SortedBundle(
                new GatheredBundle(
                    documents,
                    new PostAfterReading(stored.PostId, absent),
                    new PostAfterReading(absent.PostId, stored with { LikeCount = 1 })
                )
            ).Outcome()
        );
    }

    [SkippableFact]
    public async Task Commit_WritesTwoMembersAlone_WhereBothCountThePostsTheyAddTo()
    {
        var documents = new ExampleDocumentStore(new PostgresServer());
        var author = Guid.NewGuid();

        Assert.Equal(
            ("committed stale", "2"),
            await new SortedBundle(
                new GatheredBundle(
                    documents,
                    new PostAfterCounting(author),
                    new PostAfterCounting(author)
                )
            ).Outcome()
        );
    }

    [SkippableFact]
    public async Task Commit_WritesAVeryLargeMemberAlone_AndTheOthersAsOne()
    {
        // A bundle does not take a member with this many posts.
        const int LARGE_MEMBER_POSTS = 1000;

        Assert.Equal(
            ("committed committed committed", "4 1001"),
            await new GatheredBundle(
                new ExampleDocumentStore(new PostgresServer()),
                new AnyPost(),
                new Seeds<Post>(
                    Enumerable.Range(0, LARGE_MEMBER_POSTS)
                        .Select(index =>
                            new Post(Guid.NewGuid(), Guid.NewGuid(), $"post {index}", 0, DateTime.UnixEpoch)
                        ).ToArray()
                ),
                new AnyPost()
            ).Outcome()
        );
    }

    [SkippableFact]
    public async Task Commit_FailsEveryMemberOfABundle_WhereItLosesItsConnection()
    {
        var documents = new ExampleDocumentStore(new PostgresServer());

        Assert.Equal(
            ("failed failed failed", "6"),
            await new GatheredBundle(
                documents,
                new ConnectionLosingCommit(
                    new SeldomWrittenPostCommit(documents)
                ),
                new AnyPost(),
                new AnyPost(),
                new AnyPost()
            ).Outcome()
        );
    }

    [SkippableFact]
    public async Task Commit_FailsEveryMember_WhereTheDatabaseIsOutOfReach()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var documents = new ExampleDocumentStore(connection);

        Assert.Equal(
            "failed failed failed",
            (
                await new GatheredBundle(
                    documents,
                    new PostgresCommit(
                        new ExampleDocumentStore(
                            new NpgsqlConnectionStringBuilder(connection)
                            {
                                Port = 1,
                                Timeout = 1
                            }.ConnectionString,
                            documents.Options.DatabaseSchemaName
                        ),
                        new ExampleIdentities(),
                        new EmptyChangeStagingStores<IDocumentSession>(),
                        new ExampleBlueprint(),
                        new PostgresCountTable(documents)
                    ),
                    new AnyPost(),
                    new AnyPost(),
                    new AnyPost()
                ).Outcome()
            ).Outcomes
        );
    }

    [SkippableFact]
    public async Task Commit_WritesTheMemberOfAnAddedStoreAlone_AndTheOthersAsOne()
    {
        var documents = new ExampleDocumentStore(new PostgresServer());
        var addedStores = new EmptyChangeStagingStores<IDocumentSession>()
            .With(session =>
                new PostgresStore<User>(
                    session,
                    new UserIdentity()
                )
            );

        Assert.Equal(
            ("committed committed committed", "2 4"),
            await new GatheredBundle(
                documents,
                new SeldomWrittenPostCommit(documents, addedStores),
                addedStores,
                new AnyPost(),
                new Seed<User>(
                    new User(Guid.NewGuid(), "Ada")
                ),
                new AnyPost()
            ).Outcome()
        );
    }
}
