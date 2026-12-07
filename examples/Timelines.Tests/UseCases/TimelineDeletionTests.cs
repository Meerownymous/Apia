using Apia;
using Apia.Seeding;
using Timelines.Entities;
using Timelines.Query;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.OwnedTimelines;
using Timelines.UseCases.PostTagging;
using Timelines.UseCases.TaggedFinding;
using Timelines.UseCases.TimelineDeletion;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class TimelineDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel).Plant(memory);
        await new TimelineDeletion(memory.Branches()).Run(new DeleteTimeline(travel.OwnerId, travel.TimelineId));

        Assert.Empty(await new OwnedTimelines(memory.Recall()).Run(new ListOwnedTimelines(travel.OwnerId)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTagsOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(travel, new PostOfTimeline(postId, "Vienna", new LabelsOfPost("city"))).Plant(memory);
        await new TimelineDeletion(memory.Branches()).Run(new DeleteTimeline(travel.OwnerId, travel.TimelineId));

        Assert.Empty(await new TaggedFinding(memory.Recall()).Run(new FindTagged(travel.OwnerId, "city")));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(travel, new PostOfTimeline(postId, "Vienna")).Plant(memory);
        await new TimelineDeletion(memory.Branches()).Run(new DeleteTimeline(travel.OwnerId, travel.TimelineId));

        Assert.True(
            await new PostTagging(memory.Branches())
                .Run(new TagPost(travel.OwnerId, postId, "city"))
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
            new Seed<Timeline>(gone, new PostOfTimeline("gone")),
            new Seed<Timeline>(kept, new PostOfTimeline("kept"))
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches()).Run(new DeleteTimeline(person, gone.TimelineId));

        Assert.Equal(
            ["kept"],
            await memory.Aggregate(new ListedPosts(new TimelinePosts(kept.TimelineId)))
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
        await new Seed<Timeline>(travel).Plant(memory);

        Assert.True(
            await new TimelineDeletion(memory.Branches())
                .Run(new DeleteTimeline(Guid.NewGuid(), travel.TimelineId))
                .Match(_ => false, _ => true, _ => false)
        );
    }
}
