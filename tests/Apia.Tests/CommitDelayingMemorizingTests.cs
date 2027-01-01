using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class CommitDelayingMemorizingTests
{
    [Fact]
    public async Task Commit_IsStale_WhenTheWorkChangesWhatTheBranchRead()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var ada = new User(Guid.NewGuid(), "ada");
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(ada);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var branch = new CommitDelayingMemorizing(
            memory.Memorizing(),
            async () =>
            {
                var meddlingBranch = memory.NewBranch();
                await meddlingBranch.Save(ada with { Username = "grace" });
                await AssertBranch.Commits(() => meddlingBranch.Commit());
            }
        ).NewBranch();
        await branch.Entities<User>()
            .Entity(ada.UserId);
        await branch.Save(ada with { Username = "ada lovelace" });

        Assert.True(
            await branch.Commit()
                .Match(_ => false, stale => true)
        );
    }

    [Fact]
    public async Task Commit_KeepsTheSave_WhenTheWorkLeavesTheBranchAlone()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var ada = new User(Guid.NewGuid(), "ada");
        var branch = new CommitDelayingMemorizing(memory.Memorizing(), () => Task.CompletedTask)
            .NewBranch();
        await branch.Save(ada);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            "ada",
            await memory.Entities<User>()
                .Entity(ada.UserId)
                .Match(user => user.Username, _ => "")
        );
    }
}
