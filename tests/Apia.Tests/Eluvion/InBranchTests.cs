using Apia.Eluvion;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Eluvion;

public sealed class InBranchTests
{
    [Fact]
    public async Task Act_ShowsTheEntityInTheBranch()
    {
        var branch = new RamMemory(new ExampleBlueprint())
            .NewBranch();
        var user = new User(Guid.NewGuid(), "Ada");
        await new InBranch<User>(branch)
            .Act(user);

        Assert.Equal(
            user,
            await branch.Entities<User>()
                .EntityOrThrow(user.UserId)
        );
    }

    [Fact]
    public async Task Act_WritesNothing()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        await new InBranch<User>(memory.NewBranch())
            .Act(new User(Guid.NewGuid(), "Ada"));

        Assert.Equal(
            0,
            await memory.Recall()
                .Projection(new CountQuery<User>())
        );
    }
}
