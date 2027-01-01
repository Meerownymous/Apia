using Apia;
using Apia.Test.Shared.Backends;
using Timelines.Tests.Memory;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_GivesThePersonTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new TimelineCreation(memory.Memorizing())
            .Run(new(person, "Travel"));

        Assert.Equal(
            ["Travel"],
            (
                await new TimelinesByOwner(memory.Recall())
                    .Run(new(person))
            ).Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheIdOfTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = await new TimelineCreation(memory.Memorizing())
            .Run(new(Guid.NewGuid(), "Travel"))
            .Match(created => created.TimelineId, _ => Guid.Empty, _ => Guid.Empty);

        Assert.Equal(
            [timelineId],
            await memory.Entities<Timeline>()
                .All()
                .Select(timeline => timeline.TimelineId)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheTitleIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new TimelineCreation(
                memories.Memory()
                    .Memorizing()
            ).Run(new(Guid.NewGuid(), "  "))
                .Match(_ => false, unacceptable => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoTimeline_WhenTheTitleIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new TimelineCreation(memory.Memorizing())
            .Run(new(Guid.NewGuid(), "  "));

        Assert.Empty(
            await memory.Entities<Timeline>()
                .All()
                .ToListAsync()
        );
    }
}
