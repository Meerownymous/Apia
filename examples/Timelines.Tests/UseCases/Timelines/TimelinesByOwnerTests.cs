using Apia.Seeding;
using Xunit;
using Timelines.Tests.Backend;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelinesByOwnerTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsEveryTimelineOfThePersonByTitle(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel")
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Reading")
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Recipes")
            )
        )
            .Plant(memory);

        Assert.Equal(
            ["Reading", "Recipes", "Travel"],
            (
                await new TimelinesByOwner(memory.Recall())
                    .Run(new(person))
            )
                .Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_LeavesOutTheTimelinesOfOtherPeople(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.Empty(
            await new TimelinesByOwner(memory.Recall())
                .Run(new(Guid.NewGuid()))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsNothing_WhenThePersonHasNoTimeline(IFreshMemories memories) =>
        Assert.Empty(
            await new TimelinesByOwner(
                memories.Memory()
                    .Recall()
            )
                .Run(new(Guid.NewGuid()))
        );
}
