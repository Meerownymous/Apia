using Apia;
using Timelines.Tests.Backend;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines;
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
        await new TimelineCreation(memory.Branches())
            .Run(new(person, "Travel"));

        Assert.Equal(
            ["Travel"],
            (
                await new TimelinesByOwner(memory.Recall())
                    .Run(new(person))
            )
                .Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheTitleIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new TimelineCreation(
                memories.Memory()
                    .Branches()
            )
                .Run(new(Guid.NewGuid(), "  "))
                .Match(_ => false, unacceptable => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoTimeline_WhenTheTitleIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new TimelineCreation(memory.Branches())
            .Run(new(Guid.NewGuid(), "  "));

        Assert.Empty(
            await memory.All<Timeline>()
                .ToListAsync()
        );
    }
}
