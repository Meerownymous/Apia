using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class CommitDelayingBranchesTests
{
    [Fact]
    public async Task Commit_IsStale_WhenTheWorkChangesWhatTheBranchRead()
    {
        var memory = new RamMemory(
            new ExampleBlueprint()
        );
        var ada = new User(Guid.NewGuid(), "ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(ada);
        await seedingBranch.Commit();
        var branch = new CommitDelayingBranches(
            memory.Branches(),
            async () =>
            {
                var meddlingBranch = memory.Branches()
                    .Branch();
                await meddlingBranch.Save(ada with { Username = "grace" });
                await meddlingBranch.Commit();
            }
        ).Branch();
        await branch.Entity<User>(ada.UserId);
        await branch.Save(ada with { Username = "ada lovelace" });

        Assert.True(
            await branch.Commit()
                .Match(_ => false, stale => true)
        );
    }

    [Fact]
    public async Task Commit_KeepsTheSave_WhenTheWorkLeavesTheBranchAlone()
    {
        var memory = new RamMemory(
            new ExampleBlueprint()
        );
        var ada = new User(Guid.NewGuid(), "ada");
        var branch = new CommitDelayingBranches(memory.Branches(), () => Task.CompletedTask)
            .Branch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            "ada",
            await memory.Entity<User>(ada.UserId)
                .Match(user => user.Username, _ => "")
        );
    }
}
