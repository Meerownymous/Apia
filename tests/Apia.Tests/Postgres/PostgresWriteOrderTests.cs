using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>Tests that commits which write the same entities wait for each other and cause no deadlock.</summary>
// The order in which their branches staged the entities makes no difference.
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
            ).Number()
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
            ).Number()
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
            ).Number()
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenTwoBranchesSaveManyEntitiesInOppositeOrders()
    {
        // These are enough users for a commit to save or remove them in bulk.
        var users = new NumberedUsers(200);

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
            ).Number()
        );
    }

    [SkippableFact]
    public async Task Commit_MeetsNoDeadlock_WhenEachBranchDeletesTheManyEntitiesTheOtherSaves()
    {
        // These are enough users for a commit to save or remove them in bulk.
        var firstUsers = new NumberedUsers(200);
        var secondUsers = new NumberedUsers(200);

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
            ).Number()
        );
    }
}
