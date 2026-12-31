using Apia.Eluvion;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Eluvion;

public sealed class DeletionsInBranchTests
{
    [Fact]
    public async Task Act_DeletesEachEntityInTheBranch()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var ada = new User(Guid.NewGuid(), "Ada");
        var bob = new User(Guid.NewGuid(), "Bob");
        var grace = new User(Guid.NewGuid(), "Grace");
        await new Scenario(
            new Seed<User>(ada),
            new Seed<User>(bob),
            new Seed<User>(grace)
        ).Plant(memory);
        var branch = memory.NewBranch();
        await new DeletionsInBranch<User>(branch)
            .Act([ada, grace]);

        Assert.Equal(
            [bob],
            await branch.Entities<User>()
                .All()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Act_WritesNothing()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var ada = new User(Guid.NewGuid(), "Ada");
        await new Seed<User>(ada)
            .Plant(memory);
        await new DeletionsInBranch<User>(memory.NewBranch())
            .Act([ada]);

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<User>())
        );
    }
}
