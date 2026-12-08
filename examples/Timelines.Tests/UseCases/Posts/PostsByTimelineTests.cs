using Apia;
using Apia.Seeding;
using Xunit;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Timelines;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostsByTimelineTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsThePostsNewestFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var clock = new StepClock();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(clock.Moment(), "first"),
            new PostOfTimeline(clock.Moment(), "second"),
            new PostOfTimeline(clock.Moment(), "third")
        )
            .Plant(memory);

        Assert.Equal(
            ["third", "second", "first"],
            await new PostsByTimeline(memory.Recall())
                .Run(new(travel.OwnerId, travel.TimelineId))
                .Match(listed => listed.Select(entry => entry.Post.Content), _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsNothing_WhenTheTimelineHoldsNoPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.Equal(
            0,
            await new PostsByTimeline(memory.Recall())
                .Run(new(travel.OwnerId, travel.TimelineId))
                .Match(listed => listed.Count, _ => -1)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsOnlyThePostsOfThatTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        await new Scenario(
            new Seed<Timeline>(
                travel,
                new PostOfTimeline("Vienna")
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Reading"),
                new PostOfTimeline("A book")
            )
        )
            .Plant(memory);

        Assert.Equal(
            ["Vienna"],
            await new PostsByTimeline(memory.Recall())
                .Run(new(travel.OwnerId, travel.TimelineId))
                .Match(listed => listed.Select(entry => entry.Post.Content), _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new PostsByTimeline(memory.Recall())
                .Run(new(Guid.NewGuid(), travel.TimelineId))
                .Match(_ => false, _ => true)
        );
    }
}
