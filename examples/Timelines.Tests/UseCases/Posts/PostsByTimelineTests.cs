using Apia.Seeding;
using Apia;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases;
using Xunit;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostsByTimelineTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsThePostsNewestFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(
                new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                "first"
            ),
            new PostOfTimeline(
                new DateTime(2026, 1, 1, 12, 2, 0, DateTimeKind.Utc),
                "second"
            ),
            new PostOfTimeline(
                new DateTime(2026, 1, 1, 12, 3, 0, DateTimeKind.Utc),
                "third"
            )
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
            await new OwnedUseCase<PostsByTimeline.Wish, OneOf<IReadOnlyList<PostAndLabels>, NoSuchTimeline>>(
                memory,
                wish => wish.OwnerId,
                owned => new PostsByTimeline(owned.Recall())
            )
                .Run(new(Guid.NewGuid(), travel.TimelineId))
                .Match(_ => false, _ => true)
        );
    }
}
