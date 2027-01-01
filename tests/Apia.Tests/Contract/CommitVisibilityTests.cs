using Apia.Query;
using Apia.Test.Shared;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class CommitVisibilityTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_NeverShowsOneEntityOfACommit_WhileAnotherIsStillUnchanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var userId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(new User(userId, "stored"));
        await plantingBranch.Save(new Post(postId, userId, "stored", 0, DateTime.UnixEpoch));
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var inversions = new List<bool>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var name = $"round-{round}";
            var writingBranch = memory.NewBranch();
            await writingBranch.Save(new User(userId, name));
            await writingBranch.Save(new Post(postId, userId, name, round, DateTime.UnixEpoch));
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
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
                {
                    var isUserRenamed = await memory.Entities<User>()
                        .Entity(userId)
                        .Match(found => found.Username == name, _ => false);
                    seen |=
                        isUserRenamed
                        && await memory.Entities<Post>()
                            .Entity(postId)
                            .Match(found => found.Content != name, notFound => true);
                }
                return seen;
            });
            release.SetResult();
            await commits;
            inversions.Add(await reads);
        }

        Assert.DoesNotContain(true, inversions);
    }
}
