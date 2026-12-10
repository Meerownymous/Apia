using Apia.Composition;
using Apia.Test.Shared.Seeding;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Seeding;

public sealed class PlantableEnvelopeTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_SavesWhatTheEnvelopeWraps(ITheoryMemory backend)
    {
        var memory = new JoinedBlueprints(
            new Blueprint<User>(user => user.UserId),
            new Blueprint<Post>(post => post.PostId)
        )
            .In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new GreetingUser(ada)
            .Plant(memory);

        Assert.Equal(
            "Ada",
            await memory.Entity<User>(ada.UserId)
                .Match(found => found.Username, _ => "NotFound")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Stage_LeavesTheCommitToTheCaller(ITheoryMemory backend)
    {
        var memory = new JoinedBlueprints(
            new Blueprint<User>(user => user.UserId),
            new Blueprint<Post>(post => post.PostId)
        )
            .In(backend);
        var userId = Guid.NewGuid();
        await new GreetingUser(
            new User(userId, "Ada")
        )
            .Stage(
                memory.Branches()
                    .Branch()
            );

        Assert.True(
            await memory.Entity<User>(userId)
                .Match(_ => false, _ => true)
        );
    }
}
