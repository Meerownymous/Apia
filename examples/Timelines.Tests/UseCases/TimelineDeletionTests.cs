using Apia;
using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.UseCases.DeletingTimeline;
using Timelines.UseCases.FindingTagged;
using Timelines.UseCases.ListingTimelines;
using Timelines.UseCases.TaggingPost;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class TimelineDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        await new TimelineDeletion(memory.Branches()).Run(new DeleteTimeline(timeline.OwnerId, timeline.TimelineId));

        Assert.Empty(await new OwnedTimelines(memory.Recall()).Run(new ListTimelines(timeline.OwnerId)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTagsOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Place, "Vienna").Result();
        await new GivenTag(memory, post, "city").Result();
        await new TimelineDeletion(memory.Branches()).Run(new DeleteTimeline(timeline.OwnerId, timeline.TimelineId));

        Assert.Empty(await new TaggedFinding(memory.Recall()).Run(new FindTagged(timeline.OwnerId, "city")));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Place, "Vienna").Result();
        await new TimelineDeletion(memory.Branches()).Run(new DeleteTimeline(timeline.OwnerId, timeline.TimelineId));

        Assert.True(
            await new PostTagging(memory.Branches())
                .Run(new TagPost(post.OwnerId, post.PostId, "city"))
                .Match(_ => false, _ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsTheOtherTimelinesWithTheirPosts(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var clock = new StepClock();
        var person = Guid.NewGuid();
        var gone = await new GivenTimeline(memory, person, "Travel").Result();
        var kept = await new GivenTimeline(memory, person, "Reading").Result();
        await new GivenPost(memory, clock, gone, PostKind.Text, "gone").Result();
        await new GivenPost(memory, clock, kept, PostKind.Text, "kept").Result();
        await new TimelineDeletion(memory.Branches()).Run(new DeleteTimeline(person, gone.TimelineId));

        Assert.Equal(
            ["kept"],
            await new GivenListing(memory, kept).Select(listed => listed.Post.Content).ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();

        Assert.True(
            await new TimelineDeletion(memory.Branches())
                .Run(new DeleteTimeline(Guid.NewGuid(), timeline.TimelineId))
                .Match(_ => false, _ => true, _ => false)
        );
    }
}
