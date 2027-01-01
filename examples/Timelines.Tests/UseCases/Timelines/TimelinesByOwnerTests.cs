using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Timelines.Tests.Memory;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelinesByOwnerTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsEveryTimelineOfThePersonByTitle(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Timeline>(new Timeline(Guid.NewGuid(), person, "Travel")),
            new PlantableEntity<Timeline>(new Timeline(Guid.NewGuid(), person, "Reading")),
            new PlantableEntity<Timeline>(new Timeline(Guid.NewGuid(), person, "Recipes"))
        ).Plant(memory);

        Assert.Equal(
            ["Reading", "Recipes", "Travel"],
            (
                await new TimelinesByOwner(memory.Recall())
                    .Run(new(person))
            ).Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOutTheTimelinesOfOtherPeople(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new PlantableEntity<Timeline>(new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"))
            .Plant(memory);

        Assert.Empty(
            await new TimelinesByOwner(memory.Recall())
                .Run(new(Guid.NewGuid()))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsNothing_WhenThePersonHasNoTimeline(IFreshMemories memories) =>
        Assert.Empty(
            await new TimelinesByOwner(
                memories.Memory()
                    .Recall()
            ).Run(new(Guid.NewGuid()))
        );
}
