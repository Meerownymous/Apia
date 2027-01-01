using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases.Timelines.ByOwner;
using Timelines.Tests.Memory;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Timelines;

public sealed class TimelinesByOwnerTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ListsTheTimelinesOfThePersonByTitle(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ownerId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Timeline>(new Timeline(Guid.NewGuid(), ownerId, "Travel")),
            new PlantableEntity<Timeline>(new Timeline(Guid.NewGuid(), ownerId, "Recipes")),
            new PlantableEntity<Timeline>(new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Books"))
        ).Plant(memory);

        Assert.Equal(
            ["Recipes", "Travel"],
            (
                await new TimelinesByOwner(memory.Recall())
                    .Yield(new(ownerId))
            ).Select(timeline => timeline.Title)
        );
    }
}
