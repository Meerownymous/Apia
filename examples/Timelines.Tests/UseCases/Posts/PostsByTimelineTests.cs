using Apia;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using OneOf;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostsByTimelineTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsThePostsNewestFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(
                new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                "first"
            ),
            new BelongingPost(
                new DateTime(2026, 1, 1, 12, 2, 0, DateTimeKind.Utc),
                "second"
            ),
            new BelongingPost(
                new DateTime(2026, 1, 1, 12, 3, 0, DateTimeKind.Utc),
                "third"
            )
        ).Plant(memory);

        Assert.Equal(
            ["third", "second", "first"],
            await new PostsByTimeline(memory.Recall())
                .Run(new(travel.OwnerId, travel.TimelineId))
                .Match(listed => listed.Select(entry => entry.Post.Text), _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_NamesTheKindOfThePost_WhenItShowsNoImageAndNoVideo(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost("Vienna")
        ).Plant(memory);

        Assert.Equal(
            ["Text"],
            await new PostsByTimeline(memory.Recall())
                .Run(new(travel.OwnerId, travel.TimelineId))
                .Match(listed => listed.Select(entry => entry.Post.Kind), _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsNothing_WhenTheTimelineHoldsNoPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);

        Assert.Equal(
            0,
            await new PostsByTimeline(memory.Recall())
                .Run(new(travel.OwnerId, travel.TimelineId))
                .Match(listed => listed.Count, _ => -1)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsOnlyThePostsOfThatTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        await new Scenario(
            new PlantableEntity<Timeline>(
                travel,
                new BelongingPost("Vienna")
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Reading"),
                new BelongingPost("A book")
            )
        ).Plant(memory);

        Assert.Equal(
            ["Vienna"],
            await new PostsByTimeline(memory.Recall())
                .Run(new(travel.OwnerId, travel.TimelineId))
                .Match(listed => listed.Select(entry => entry.Post.Text), _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new PostsByTimeline(owned.Recall())
            ).Run(new(Guid.NewGuid(), travel.TimelineId))
                .Match(_ => false, noSuchTimeline => true)
        );
    }
}
