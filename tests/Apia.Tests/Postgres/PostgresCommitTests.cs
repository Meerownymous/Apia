using System.Data;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>What a commit leaves Postgres to compare with other commits, on a real database.</summary>
public sealed class PostgresCommitTests
{
    /// <summary>The commits or reads that take turns at the connections of a pool of two.</summary>
    private const int TURNS = 4;

    /// <summary>The key of the advisory lock that an added store takes.</summary>
    private const int LOCK_KEY = 4242;

    [SkippableFact]
    public async Task Commit_LocksNoWholeTable_WhenItSavesANewPostIntoSmallTables()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = Memory(connection, schema);
        await Saved(
            memory,
            NewPost()
        );

        Assert.Equal(
            0,
            await WholeTableLocks(
                connection,
                schema,
                () =>
                    Saved(
                        memory,
                        NewPost()
                    )
            )
        );
    }

    [SkippableFact]
    public async Task Commit_LocksNoWholeTable_WhenItChangesAPostItReadFromSmallTables()
    {
        var connection = RequiredConnection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = Memory(connection, schema);
        var post = NewPost();
        await Saved(memory, post);

        Assert.Equal(
            0,
            await WholeTableLocks(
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
            )
        );
    }

    [SkippableFact]
    public async Task Commit_HandsTheNextCommitNoSettingThatAnAddedStoreLeftBehind()
    {
        var timeouts = new List<string>();
        // Two connections carry every commit, and the first one creates a table on a connection of its own.
        var memory = new PostgresMemory(
            $"{RequiredConnection()};Maximum Pool Size=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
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
            await Saved(
                memory,
                NewPost()
            );

        Assert.Equal(
            Enumerable.Repeat("0", TURNS),
            timeouts
        );
    }

    [SkippableFact]
    public async Task Projection_HandsTheNextWarpNoSettingThatAWarpLeftBehind()
    {
        var timeouts = new List<string>();
        var memory = new PostgresMemory(
            $"{RequiredConnection()};Maximum Pool Size=2;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            documents =>
                new EmptyWarps()
                    .With(
                        new TimeoutSettingWarp(documents, timeouts)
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
        var connection = RequiredConnection();
        var memory = new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            _ => new EmptyWarps(),
            new EmptyChangeStagingStores<IDocumentSession>()
                .With(session =>
                    new FailingLockTakingStore(
                        session,
                        new PostgresStore<Post>(
                            session,
                            new AsIdentity<Post>(post => post.PostId)
                        )
                    )
                ),
            new EntityBlueprint<Post>(post => post.PostId)
        );
        await Failed(() =>
            Saved(
                memory,
                NewPost()
            )
        );
        await using var database = NpgsqlDataSource.Create(connection);
        await using var watching = await database.OpenConnectionAsync();

        Assert.Equal(
            0,
            await Scalar(
                watching,
                $"select count(*) from pg_locks where locktype = 'advisory' and objid = {LOCK_KEY}"
            )
        );
    }

    /// <summary>
    /// The predicate locks on a whole table of the schema that the work leaves behind, with the tables analysed as small
    /// ahead of it.
    /// </summary>
    private static async Task<long> WholeTableLocks(string connection, string schema, Func<Task> work)
    {
        await using var database = NpgsqlDataSource.Create(connection);
        await using var watching = await database.OpenConnectionAsync();
        await using (var analysing = new NpgsqlCommand($"analyze {schema}.mt_doc_post_ab04df70, {schema}.mt_doc_revisionpost_66a1f4ea", watching))
            await analysing.ExecuteNonQueryAsync();
        // A serializable transaction that began earlier and runs on keeps the predicate locks of the work after its commit.
        await using var overlapping = await database.OpenConnectionAsync();
        await using var transaction = await overlapping.BeginTransactionAsync(IsolationLevel.Serializable);
        await Scalar(overlapping, "select 1");
        await work();
        return await Scalar(
            watching,
            "select count(*) from pg_locks l join pg_class c on c.oid = l.relation "
            + "join pg_namespace n on n.oid = c.relnamespace "
            + $"where l.mode = 'SIReadLock' and l.locktype = 'relation' and n.nspname = '{schema}'"
        );
    }

    /// <summary>The number a statement answers with.</summary>
    private static async Task<long> Scalar(NpgsqlConnection connection, string statement)
    {
        await using var command = new NpgsqlCommand(statement, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    /// <summary>The memory of posts in the schema.</summary>
    private static IMemory Memory(string connection, string schema) =>
        new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<Post>(post => post.PostId)
        );

    /// <summary>Saves the post in a commit of its own.</summary>
    private static async Task Saved(IMemory memory, Post post)
    {
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();
    }

    /// <summary>
    /// The given store of posts, noting the statement timeout of the session at each write and setting one for the session.
    /// </summary>
    private sealed class TimeoutSettingStore(IDocumentSession session, ICollection<string> timeouts, IStore<Post> inner)
        : StoreEnvelope<Post>(
            inner.Entity,
            inner.Versions,
            inner.All,
            inner.Matching,
            async (saved, removed, reads) =>
            {
                await using (var reading = new NpgsqlCommand("show statement_timeout", session.Connection))
                    timeouts.Add(
                        Convert.ToString(await reading.ExecuteScalarAsync()) ?? string.Empty
                    );
                await using (var setting = new NpgsqlCommand("set statement_timeout = '1234ms'", session.Connection))
                    await setting.ExecuteNonQueryAsync();
                await inner.Write(saved, removed, reads);
            }
        );

    /// <summary>
    /// A warp that counts no post, noting the statement timeout of its session and setting one for the session.
    /// </summary>
    private sealed class TimeoutSettingWarp(IDocumentStore documents, ICollection<string> timeouts)
        : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
            async (_, _, _) =>
            {
                await using var connection = documents.Storage.Database.CreateConnection();
                await connection.OpenAsync();
                await using (var reading = new NpgsqlCommand("show statement_timeout", connection))
                    timeouts.Add(
                        Convert.ToString(await reading.ExecuteScalarAsync()) ?? string.Empty
                    );
                await using (var setting = new NpgsqlCommand("set statement_timeout = '1234ms'", connection))
                    await setting.ExecuteNonQueryAsync();
                return 0;
            }
        );

    /// <summary>
    /// A store of posts that takes an advisory lock for the session and then refuses to write, its reads those of the given
    /// store.
    /// </summary>
    private sealed class FailingLockTakingStore(IDocumentSession session, IStore<Post> inner)
        : StoreEnvelope<Post>(
            inner.Entity,
            inner.Versions,
            inner.All,
            inner.Matching,
            async (_, _, _) =>
            {
                await using (var locking = new NpgsqlCommand($"select pg_advisory_lock({LOCK_KEY})", session.Connection))
                    await locking.ExecuteNonQueryAsync();
                throw new InvalidOperationException("The store refuses every write.");
            }
        );

    /// <summary>Runs the work, which fails as the store refuses it.</summary>
    private static async Task Failed(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (InvalidOperationException)
        {
            // The refusal of the store is the failure the test asks for.
        }
    }

    private static Post NewPost() => new(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);

    private static string RequiredConnection()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        return connection;
    }
}
