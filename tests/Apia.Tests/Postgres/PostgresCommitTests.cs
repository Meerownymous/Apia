using Apia.Memory.Store;
using Apia.Test.Shared.Databases;
using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Seeding;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>Tests of what a commit locks in Postgres and leaves on its connection, with a real database.</summary>
public sealed class PostgresCommitTests
{
    [SkippableFact]
    public async Task Commit_LocksNoWholeTable_WhenItSavesANewPostIntoSmallTables()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<Post>(post => post.PostId)
        );
        await new AnyPost()
            .Plant(memory);

        Assert.Equal(
            0,
            await new WholeTableLockCount(
                connection,
                schema,
                () =>
                    new AnyPost()
                        .Plant(memory)
            ).Number()
        );
    }

    [SkippableFact]
    public async Task Commit_LocksNoWholeTable_WhenItChangesAPostItReadFromSmallTables()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<Post>(post => post.PostId)
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);

        Assert.Equal(
            0,
            await new WholeTableLockCount(
                connection,
                schema,
                async () =>
                {
                    var branch = memory.NewBranch();
                    await branch.Entities<Post>()
                        .Entity(post.PostId);
                    await branch.Save(post with { LikeCount = 1 });
                    await branch.Commit();
                }
            ).Number()
        );
    }

    [SkippableFact]
    public async Task Commit_HandsTheNextCommitNoSettingThatAnAddedStoreLeftBehind()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        const int TURNS = 4;
        var timeouts = new List<string>();
        // All commits share two connections, and the first commit creates a table on a connection of its own.
        var memory = new PostgresMemory(
            $"{connection};Maximum Pool Size=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            _ => new EmptyWarps(),
            new EmptyChangeStagingStores<IDocumentSession>()
                .With(session =>
                    new TimeoutSettingStore(
                        session,
                        timeouts,
                        new PostgresStore<Post>(
                            session,
                            new AsIdentity<Post>(post => post.PostId)
                        )
                    )
                ),
            new EntityBlueprint<Post>(post => post.PostId)
        );
        foreach (var _ in Enumerable.Range(0, TURNS))
            await new AnyPost()
                .Plant(memory);

        Assert.Equal(
            Enumerable.Repeat("0", TURNS),
            timeouts
        );
    }

    [SkippableFact]
    public async Task Projection_HandsTheNextWarpNoSettingThatAWarpLeftBehind()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        // The reads share a pool of two connections.
        const int TURNS = 4;
        var timeouts = new List<string>();
        var memory = new PostgresMemory(
            $"{connection};Maximum Pool Size=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            documents =>
                new EmptyWarps()
                    .With(
                        new SessionTimeoutWarp(documents, timeouts)
                    ),
            new EntityBlueprint<Post>(post => post.PostId)
        );
        foreach (var _ in Enumerable.Range(0, TURNS))
            await memory.Recall()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                );

        Assert.Equal(
            Enumerable.Repeat("0", TURNS),
            timeouts
        );
    }

    [SkippableFact]
    public async Task Commit_LeavesNoLockOfAnAddedStoreBehind_WhenItFails()
    {
        const int LOCK_KEY = 4242;
        var connection = new PostgresServer()
            .ConnectionString();
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            _ => new EmptyWarps(),
            new EmptyChangeStagingStores<IDocumentSession>()
                .With(session =>
                    new FailingLockTakingStore(
                        session,
                        LOCK_KEY,
                        new PostgresStore<Post>(
                            session,
                            new AsIdentity<Post>(post => post.PostId)
                        )
                    )
                ),
            new EntityBlueprint<Post>(post => post.PostId)
        );
        try
        {
            await new AnyPost()
                .Plant(memory);
        }
        catch (InvalidOperationException)
        {
            // The test expects this failure, for the store refuses the write.
        }
        await using var database = NpgsqlDataSource.Create(connection);

        Assert.Equal(
            0,
            await new StatementCount(
                database,
                $"select count(*) from pg_locks where locktype = 'advisory' and objid = {LOCK_KEY}"
            ).Number()
        );
    }
}
