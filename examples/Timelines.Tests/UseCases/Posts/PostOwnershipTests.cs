using Apia.Seeding;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostOwnershipTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Includes_ThePostOfThePerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "mine")
        )
            .Plant(memory);

        Assert.True(
            await new PostOwnership(memory.Recall(), travel.OwnerId)
                .Includes(postId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Includes_NoPostOfSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "mine")
        )
            .Plant(memory);

        Assert.False(
            await new PostOwnership(memory.Recall(), Guid.NewGuid())
                .Includes(postId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Includes_NoUnknownPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "mine")
        )
            .Plant(memory);

        Assert.False(
            await new PostOwnership(memory.Recall(), travel.OwnerId)
                .Includes(Guid.NewGuid())
        );
    }
}
