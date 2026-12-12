using Apia.Memory.Branch;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class QuestionForbiddingBranchesTests
{
    [Fact]
    public async Task Entity_ReadsTheEntityById()
    {
        var memory = new RamMemory(
            new ExampleBlueprint()
        );
        var ada = new User(Guid.NewGuid(), "ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(ada);
        await seedingBranch.Commit();

        Assert.Equal(
            "ada",
            await new QuestionForbiddingBranches(memory.Branches())
                .Branch()
                .Entity<User>(ada.UserId)
                .Match(user => user.Username, _ => "")
        );
    }

    [Fact]
    public async Task All_Throws() => await
        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await new QuestionForbiddingBranches(
                new RamMemory(
                    new ExampleBlueprint()
                ).Branches()
            ).Branch()
                .All<User>()
                .ToListAsync()
        );
}
