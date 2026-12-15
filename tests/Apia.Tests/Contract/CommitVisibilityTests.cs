using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>A read beside a running commit sees that commit whole or none of it.</summary>
public sealed class CommitVisibilityTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_NeverShowsOneEntityOfACommit_WhileAnotherIsStillUnchanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var userId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(
            new User(userId, "seeded")
        );
        await seedingBranch.Save(
            new Post(postId, userId, "seeded", 0, DateTime.UnixEpoch)
        );
        await seedingBranch.Commit();
        var inversions = new List<bool>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var name = $"round-{round}";
            var writingBranch = memory.NewBranch();
            await writingBranch.Save(
                new User(userId, name)
            );
            await writingBranch.Save(
                new Post(postId, userId, name, round, DateTime.UnixEpoch)
            );
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Both sides are scheduled and waiting before the gate opens, so the reader runs beside
            // the commit.
            var commits = Task.Run(async () =>
            {
                await release.Task;
                return await writingBranch.Commit();
            });
            var reads = Task.Run(async () =>
            {
                await release.Task;
                var seen = false;
                foreach (var look in Enumerable.Range(0, 100))
                    // The user is read first, so finding it written means the commit it belongs to has
                    // gone out. The post, read after that, can only still be unchanged where a commit
                    // became visible one after another.
                    seen |=
                        await memory.Entities<User>()
                            .Entity(userId)
                            .Match(found => found.Username == name, _ => false)
                        && await memory.Entities<Post>()
                            .Entity(postId)
                            .Match(found => found.Content != name, notFound => true);
                return seen;
            });
            release.SetResult();
            await commits;
            inversions.Add(await reads);
        }

        Assert.DoesNotContain(true, inversions);
    }
}
