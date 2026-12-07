using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.UseCases.ListingTimelines;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class OwnedTimelinesTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsEveryTimelineOfThePersonByTitle(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new GivenTimeline(memory, person, "Travel").Result();
        await new GivenTimeline(memory, person, "Reading").Result();
        await new GivenTimeline(memory, person, "Recipes").Result();

        Assert.Equal(
            ["Reading", "Recipes", "Travel"],
            (await new OwnedTimelines(memory.Recall()).Run(new ListTimelines(person))).Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_LeavesOutTheTimelinesOfOtherPeople(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();

        Assert.Empty(await new OwnedTimelines(memory.Recall()).Run(new ListTimelines(Guid.NewGuid())));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsNothing_WhenThePersonHasNoTimeline(IFreshMemories memories) =>
        Assert.Empty(await new OwnedTimelines(memories.Memory().Recall()).Run(new ListTimelines(Guid.NewGuid())));
}
