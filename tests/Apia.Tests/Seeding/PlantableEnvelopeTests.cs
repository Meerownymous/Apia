using Apia.Memory.Blueprint;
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
        var memory = new JoinedBlueprint(
            new EntityBlueprint<User>(user => user.UserId),
            new EntityBlueprint<Post>(post => post.PostId)
        ).In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new GreetingUser(ada)
            .Plant(memory);

        Assert.Equal(
            "Ada",
            await memory.Entities<User>()
                .Entity(ada.UserId)
                .Match(found => found.Username, _ => "NotFound")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Stage_LeavesTheCommitToTheCaller(ITheoryMemory backend)
    {
        var memory = new JoinedBlueprint(
            new EntityBlueprint<User>(user => user.UserId),
            new EntityBlueprint<Post>(post => post.PostId)
        ).In(backend);
        var userId = Guid.NewGuid();
        await new GreetingUser(
            new User(userId, "Ada")
        ).Stage(
            memory.NewBranch()
        );

        Assert.True(
            await memory.Entities<User>()
                .Entity(userId)
                .Match(_ => false, notFound => true)
        );
    }
}
