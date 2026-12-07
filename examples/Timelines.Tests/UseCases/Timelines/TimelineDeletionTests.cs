using Apia;
using Apia.Seeding;
using Xunit;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts.PostTagging;
using Timelines.UseCases.Posts.Shared;
using Timelines.UseCases.Posts.TaggedPostListing;
using Timelines.UseCases.Timelines.Data;
using Timelines.UseCases.Timelines.OwnedTimelineListing;
using Timelines.UseCases.Timelines.TimelineDeletion;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await new OwnedTimelineListing(memory.Recall())
                .Run(new(travel.OwnerId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTagsOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(
                postId,
                "Vienna",
                new LabelsOfPost("city")
            )
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await new TaggedPostListing(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "Vienna")
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.True(
            await new PostTagging(memory.Branches())
                .Run(new(travel.OwnerId, postId, "city"))
                .Match(_ => false, _ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsTheOtherTimelinesWithTheirPosts(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var gone = new Timeline(Guid.NewGuid(), person, "Travel");
        var kept = new Timeline(Guid.NewGuid(), person, "Reading");
        await new Scenario(
            new Seed<Timeline>(
                gone,
                new PostOfTimeline("gone")
            ),
            new Seed<Timeline>(
                kept,
                new PostOfTimeline("kept")
            )
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(person, gone.TimelineId));

        Assert.Equal(
            ["kept"],
            await memory.Aggregate(
                new ListedPosts(
                    new TimelinePosts(kept.TimelineId)
                )
            )
                .Select(listed => listed.Post.Content)
                .ToListAsync()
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
            await new TimelineDeletion(memory.Branches())
                .Run(new(Guid.NewGuid(), travel.TimelineId))
                .Match(_ => false, _ => true, _ => false)
        );
    }
}
