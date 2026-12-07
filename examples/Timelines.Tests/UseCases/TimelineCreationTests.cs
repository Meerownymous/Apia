using Apia;
using Timelines.Tests.Backend;
using Timelines.UseCases.OwnedTimelines;
using Timelines.UseCases.TimelineCreation;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class TimelineCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_GivesThePersonTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new TimelineCreation(memory.Branches()).Run(new CreateTimeline(person, "Travel"));

        Assert.Equal(
            ["Travel"],
            (await new OwnedTimelines(memory.Recall()).Run(new ListOwnedTimelines(person))).Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenTheTitleIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new TimelineCreation(memories.Memory().Branches())
                .Run(new CreateTimeline(Guid.NewGuid(), "  "))
                .Match(_ => false, _ => true, _ => false)
        );
}
