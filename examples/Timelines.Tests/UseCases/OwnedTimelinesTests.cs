using Apia.Seeding;
using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.UseCases.OwnedTimelines;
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
        await new Scenario(
            new Seed<Timeline>(new Timeline(Guid.NewGuid(), person, "Travel")),
            new Seed<Timeline>(new Timeline(Guid.NewGuid(), person, "Reading")),
            new Seed<Timeline>(new Timeline(Guid.NewGuid(), person, "Recipes"))
        )
            .Plant(memory);

        Assert.Equal(
            ["Reading", "Recipes", "Travel"],
            (await new OwnedTimelines(memory.Recall()).Run(new ListOwnedTimelines(person))).Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_LeavesOutTheTimelinesOfOtherPeople(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel).Plant(memory);

        Assert.Empty(await new OwnedTimelines(memory.Recall()).Run(new ListOwnedTimelines(Guid.NewGuid())));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsNothing_WhenThePersonHasNoTimeline(IFreshMemories memories) =>
        Assert.Empty(await new OwnedTimelines(memories.Memory().Recall()).Run(new ListOwnedTimelines(Guid.NewGuid())));
}
