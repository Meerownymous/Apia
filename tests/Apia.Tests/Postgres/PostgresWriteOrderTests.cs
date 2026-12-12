using System.Diagnostics;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>
/// Commits that write the same entities wait for each other in whatever order their branches staged them, and Postgres
/// detects no deadlock between them.
/// </summary>
public sealed class PostgresWriteOrderTests
{
    private const int COMMIT_PAIRS = 10;

    /// <summary>More entities than a commit saves one at a time, and more than it removes one at a time.</summary>
    private const int MANY_USERS = 200;

    /// <summary>How long the backends of a database take at most to end once their connections closed.</summary>
    private const int MAX_BACKEND_EXIT_MS = 10_000;

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenTwoBranchesSaveTheSameEntitiesInOppositeOrders()
    {
        var users = Users(12);

        Assert.Equal(
            0,
            await DeadlockCount(
                async branch =>
                {
                    foreach (var user in users)
                        await branch.Save(user);
                },
                async branch =>
                {
                    foreach (var user in users)
                        await branch.Save(user);
                },
                async branch =>
                {
                    foreach (var user in Enumerable.Reverse(users))
                        await branch.Save(user);
                }
            )
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenTwoBranchesSaveDifferentEntitiesInOppositeOrders()
    {
        var users = Users(12);
        var posts = users
            .Select(user => new Post(Guid.NewGuid(), user.UserId, "post", 0, DateTime.UnixEpoch))
            .ToList();

        Assert.Equal(
            0,
            await DeadlockCount(
                async branch =>
                {
                    foreach (var user in users)
                        await branch.Save(user);
                    foreach (var post in posts)
                        await branch.Save(post);
                },
                async branch =>
                {
                    foreach (var user in users)
                        await branch.Save(user);
                    foreach (var post in posts)
                        await branch.Save(post);
                },
                async branch =>
                {
                    foreach (var post in posts)
                        await branch.Save(post);
                    foreach (var user in users)
                        await branch.Save(user);
                }
            )
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenEachBranchDeletesWhatTheOtherSaves()
    {
        var firstUsers = Users(12);
        var secondUsers = Users(12);

        Assert.Equal(
            0,
            await DeadlockCount(
                async branch =>
                {
                    foreach (var user in firstUsers.Concat(secondUsers))
                        await branch.Save(user);
                },
                async branch =>
                {
                    foreach (var user in firstUsers)
                        await branch.Save(user);
                    foreach (var user in secondUsers)
                        await branch.Delete<User>(user.UserId);
                },
                async branch =>
                {
                    foreach (var user in secondUsers)
                        await branch.Save(user);
                    foreach (var user in firstUsers)
                        await branch.Delete<User>(user.UserId);
                }
            )
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenTwoBranchesSaveManyEntitiesInOppositeOrders()
    {
        var users = Users(MANY_USERS);

        Assert.Equal(
            0,
            await DeadlockCount(
                async branch =>
                {
                    foreach (var user in users)
                        await branch.Save(user);
                },
                async branch =>
                {
                    foreach (var user in users)
                        await branch.Save(user);
                },
                async branch =>
                {
                    foreach (var user in Enumerable.Reverse(users))
                        await branch.Save(user);
                }
            )
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenEachBranchDeletesTheManyEntitiesTheOtherSaves()
    {
        var firstUsers = Users(MANY_USERS);
        var secondUsers = Users(MANY_USERS);

        Assert.Equal(
            0,
            await DeadlockCount(
                async branch =>
                {
                    foreach (var user in firstUsers.Concat(secondUsers))
                        await branch.Save(user);
                },
                async branch =>
                {
                    foreach (var user in firstUsers)
                        await branch.Save(user);
                    foreach (var user in secondUsers)
                        await branch.Delete<User>(user.UserId);
                },
                async branch =>
                {
                    foreach (var user in secondUsers)
                        await branch.Save(user);
                    foreach (var user in firstUsers)
                        await branch.Delete<User>(user.UserId);
                }
            )
        );
    }

    /// <summary>
    /// How many deadlocks Postgres detects while pairs of commits race in a database of their own, each pair once the
    /// seeding has gone through.
    /// </summary>
    private static async Task<long> DeadlockCount(
        Func<IBranch, Task> seeding, Func<IBranch, Task> firstStaging, Func<IBranch, Task> secondStaging
    )
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, connection);
        var database = new TemporaryPostgresDatabase(variable);
        database.Create();
        try
        {
            var raced = Environment.GetEnvironmentVariable(variable) ?? string.Empty;
            var deadlocksBefore = await Deadlocks(raced);
            using (var store = Store(raced))
            {
                var memory = Memory(store);
                foreach (var _ in Enumerable.Range(0, COMMIT_PAIRS))
                {
                    await Committed(memory, seeding);
                    await Task.WhenAll(
                        Task.Run(() => Committed(memory, firstStaging)),
                        Task.Run(() => Committed(memory, secondStaging))
                    );
                }
            }
            return await Deadlocks(raced) - deadlocksBefore;
        }
        finally
        {
            database.Drop();
        }
    }

    /// <summary>
    /// The deadlocks Postgres counted in the database, once every other backend of it has ended and so handed over its
    /// statistics.
    /// </summary>
    private static async Task<long> Deadlocks(string connection)
    {
        await using var source = NpgsqlDataSource.Create(
            new NpgsqlConnectionStringBuilder(connection) { Pooling = false }
        );
        var patience = Stopwatch.StartNew();
        while (
            patience.ElapsedMilliseconds < MAX_BACKEND_EXIT_MS &&
            await Scalar(
                source,
                "select count(*) from pg_stat_activity where datname = current_database() and pid <> pg_backend_pid()"
            ) > 0
        )
            await Task.Delay(50);
        await Scalar(source, "select count(*) from (select pg_stat_clear_snapshot()) cleared");
        return await Scalar(source, "select deadlocks from pg_stat_database where datname = current_database()");
    }

    /// <summary>The number a statement answers with.</summary>
    private static async Task<long> Scalar(NpgsqlDataSource source, string statement)
    {
        await using var command = source.CreateCommand(statement);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    /// <summary>A store of users and posts whose connections end their backend once they close.</summary>
    private static DocumentStore Store(string connection) =>
        DocumentStore.For(options =>
        {
            options.Connection($"{connection};Pooling=false");
            options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
            options.Schema.For<User>()
                .Identity(user => user.UserId);
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
        });

    /// <summary>The memory of the store.</summary>
    private static IMemory Memory(IDocumentStore store) =>
        new PostgresMemory(
            store,
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(2, 2)
            ),
            new ExampleBlueprint()
        );

    /// <summary>Users, as many as given.</summary>
    private static IReadOnlyList<User> Users(int count) =>
        Enumerable.Range(0, count)
            .Select(number => new User(Guid.NewGuid(), $"user-{number}"))
            .ToList();

    /// <summary>Whether a branch of the memory commits what is staged there.</summary>
    private static async Task<bool> Committed(IMemory memory, Func<IBranch, Task> staging)
    {
        var branch = memory.Branches()
            .Branch();
        await staging(branch);
        return await branch.Commit()
            .Match(committed => true, _ => false);
    }
}
