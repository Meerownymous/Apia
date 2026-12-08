using Apia.Seeding;
using Timelines.Tests.Backend;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineOwnershipTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Includes_TheTimelineOfThePerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelineOwnership(memory.Recall(), travel.OwnerId)
                .Includes(travel.TimelineId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Includes_NoTimelineOfSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.False(
            await new TimelineOwnership(memory.Recall(), Guid.NewGuid())
                .Includes(travel.TimelineId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Includes_NoUnknownTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.False(
            await new TimelineOwnership(memory.Recall(), travel.OwnerId)
                .Includes(Guid.NewGuid())
        );
    }
}
