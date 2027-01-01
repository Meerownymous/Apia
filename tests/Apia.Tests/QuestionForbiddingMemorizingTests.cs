using Apia.Memory.Branch;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class QuestionForbiddingMemorizingTests
{
    [Fact]
    public async Task Entity_ReadsTheEntityById()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var ada = new User(Guid.NewGuid(), "ada");
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(ada);
        await AssertBranch.Commits(() => plantingBranch.Commit());

        Assert.Equal(
            "ada",
            await new QuestionForbiddingMemorizing(memory.Memorizing())
                .NewBranch()
                .Entities<User>()
                .Entity(ada.UserId)
                .Match(user => user.Username, _ => "")
        );
    }

    [Fact]
    public async Task All_Throws() => await
        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await new QuestionForbiddingMemorizing(
                new RamMemory(new ExampleBlueprint())
                    .Memorizing()
            ).NewBranch()
                .Entities<User>()
                .All()
                .ToListAsync()
        );
}
