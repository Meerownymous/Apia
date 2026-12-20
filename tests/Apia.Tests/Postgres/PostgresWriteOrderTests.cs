using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>
/// Commits that write the same entities wait for each other in whatever order their branches staged them, and Postgres
/// detects no deadlock between them.
/// </summary>
public sealed class PostgresWriteOrderTests
{
    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenTwoBranchesSaveTheSameEntitiesInOppositeOrders()
    {
        var users = new NumberedUsers(12);

        Assert.Equal(
            0,
            await new DeadlockCount(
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
            ).Taken()
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenTwoBranchesSaveDifferentEntitiesInOppositeOrders()
    {
        var users = new NumberedUsers(12);
        var posts = users
            .Select(user => new Post(Guid.NewGuid(), user.UserId, "post", 0, DateTime.UnixEpoch))
            .ToList();

        Assert.Equal(
            0,
            await new DeadlockCount(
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
            ).Taken()
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenEachBranchDeletesWhatTheOtherSaves()
    {
        var firstUsers = new NumberedUsers(12);
        var secondUsers = new NumberedUsers(12);

        Assert.Equal(
            0,
            await new DeadlockCount(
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
            ).Taken()
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenTwoBranchesSaveManyEntitiesInOppositeOrders()
    {
        // More entities than a commit saves one at a time, and more than it removes one at a time.
        const int MANY_USERS = 200;
        var users = new NumberedUsers(MANY_USERS);

        Assert.Equal(
            0,
            await new DeadlockCount(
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
            ).Taken()
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenEachBranchDeletesTheManyEntitiesTheOtherSaves()
    {
        // More entities than a commit saves one at a time, and more than it removes one at a time.
        const int MANY_USERS = 200;
        var firstUsers = new NumberedUsers(MANY_USERS);
        var secondUsers = new NumberedUsers(MANY_USERS);

        Assert.Equal(
            0,
            await new DeadlockCount(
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
            ).Taken()
        );
    }
}
