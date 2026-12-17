using System.Data;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Postgres;
using Apia.Tests.Entities;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>What a commit leaves Postgres to compare with other commits, on a real database.</summary>
public sealed class PostgresCommitTests
{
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

    /// <summary>
    /// The predicate locks on a whole table of the schema that the work leaves behind, with the tables analysed as small
    /// ahead of it.
    /// </summary>
    private static async Task<long> WholeTableLocks(string connection, string schema, Func<Task> work)
    {
        await using var database = NpgsqlDataSource.Create(connection);
        await using var watching = await database.OpenConnectionAsync();
        await using (var analysing = new NpgsqlCommand($"analyze {schema}.mt_doc_post, {schema}.mt_doc_revisionpost", watching))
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
