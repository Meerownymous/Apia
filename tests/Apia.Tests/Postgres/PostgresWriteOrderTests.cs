using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>Commits that write the same entities wait for each other, in whatever order their branches staged them.</summary>
public sealed class PostgresWriteOrderTests
{
    private const int COMMIT_PAIRS = 10;

    /// <summary>Shorter than the second after which Postgres looks for a deadlock.</summary>
    private const int LOCK_TIMEOUT_MS = 800;

    [SkippableFact]
    public async Task Commit_IsCommitted_WhenTwoBranchesSaveTheSameEntitiesInOppositeOrders()
    {
        var users = Users();

        Assert.Equal(
            COMMIT_PAIRS * 2,
            await CommittedCount(
                Memory(),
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
    public async Task Commit_IsCommitted_WhenTwoBranchesSaveDifferentEntitiesInOppositeOrders()
    {
        var users = Users();
        var posts = users
            .Select(user => new Post(Guid.NewGuid(), user.UserId, "post", 0, DateTime.UnixEpoch))
            .ToList();

        Assert.Equal(
            COMMIT_PAIRS * 2,
            await CommittedCount(
                Memory(),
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
    public async Task Commit_IsCommitted_WhenOneBranchDeletesWhatTheOtherSaves()
    {
        var firstUsers = Users();
        var secondUsers = Users();

        Assert.Equal(
            COMMIT_PAIRS * 2,
            await CommittedCount(
                Memory(),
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

    /// <summary>A memory whose commits throw where they wait for a lock as long as in a deadlock.</summary>
    private static IMemory Memory()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        return new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection($"{connection};Maximum Pool Size=4;Options=-c lock_timeout={LOCK_TIMEOUT_MS}");
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<User>()
                    .Identity(user => user.UserId);
                options.Schema.For<Post>()
                    .Identity(post => post.PostId);
            }),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(2, 2)
            ),
            new ExampleBlueprint()
        );
    }

    /// <summary>A few users.</summary>
    private static IReadOnlyList<User> Users() =>
        Enumerable.Range(0, 12)
            .Select(number => new User(Guid.NewGuid(), $"user-{number}"))
            .ToList();

    /// <summary>How many of the commits go through, pairs of them racing, each pair once the seeding has gone through.</summary>
    private static async Task<int> CommittedCount(
        IMemory memory, Func<IBranch, Task> seeding, Func<IBranch, Task> firstStaging, Func<IBranch, Task> secondStaging
    )
    {
        var committedCount = 0;
        foreach (var _ in Enumerable.Range(0, COMMIT_PAIRS))
        {
            await Committed(memory, seeding);
            committedCount += (
                await Task.WhenAll(
                    Task.Run(() => Committed(memory, firstStaging)),
                    Task.Run(() => Committed(memory, secondStaging))
                )
            )
                .Count(committed => committed);
        }
        return committedCount;
    }

    /// <summary>Whether a branch of the memory commits what is staged there.</summary>
    private static async Task<bool> Committed(IMemory memory, Func<IBranch, Task> staging)
    {
        var branch = memory.Branches()
            .Branch();
        await staging(branch);
        return await branch.Commit()
            .Match(_ => true, _ => false);
    }
}
