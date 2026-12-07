using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.UseCases.Posting;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class TimelinePostingTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemembersAPlace(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        await new GivenPost(memory, new StepClock(), timeline, PostKind.Place, "Café Central, Vienna").Result();

        Assert.Equal(
            (PostKind.Place, "Café Central, Vienna"),
            (await new GivenListing(memory, timeline).Result()).Select(listed => (listed.Post.Kind, listed.Post.Content)).Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemembersALink(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Reading").Result();
        await new GivenPost(memory, new StepClock(), timeline, PostKind.Link, "https://example.org/article").Result();

        Assert.Equal(
            (PostKind.Link, "https://example.org/article"),
            (await new GivenListing(memory, timeline).Result()).Select(listed => (listed.Post.Kind, listed.Post.Content)).Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemembersAText(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Recipes").Result();
        await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "Two eggs, one pinch of salt").Result();

        Assert.Equal(
            (PostKind.Text, "Two eggs, one pinch of salt"),
            (await new GivenListing(memory, timeline).Result()).Select(listed => (listed.Post.Kind, listed.Post.Content)).Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsTheMomentOfPosting_OnEveryBackend(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "Arrived").Result();

        Assert.Equal(post.PostedAt, (await new GivenListing(memory, timeline).Result()).Single().Post.PostedAt);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenALinkIsNoWebAddress(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Reading").Result();

        Assert.True(
            (await new TimelinePosting(memory.Branches(), new StepClock())
                .Run(new PostToTimeline(timeline.OwnerId, timeline.TimelineId, PostKind.Link, "not an address"))
            )
            .Match(_ => false, _ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenALinkUsesAnotherScheme(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Reading").Result();

        Assert.True(
            (await new TimelinePosting(memory.Branches(), new StepClock())
                .Run(new PostToTimeline(timeline.OwnerId, timeline.TimelineId, PostKind.Link, "ftp://example.org/file"))
            )
            .Match(_ => false, _ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenATextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Recipes").Result();

        Assert.True(
            (await new TimelinePosting(memory.Branches(), new StepClock())
                .Run(new PostToTimeline(timeline.OwnerId, timeline.TimelineId, PostKind.Text, "   "))
            )
            .Match(_ => false, _ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenAPlaceIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();

        Assert.True(
            (await new TimelinePosting(memory.Branches(), new StepClock())
                .Run(new PostToTimeline(timeline.OwnerId, timeline.TimelineId, PostKind.Place, ""))
            )
            .Match(_ => false, _ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();

        Assert.True(
            (await new TimelinePosting(memory.Branches(), new StepClock())
                .Run(new PostToTimeline(Guid.NewGuid(), timeline.TimelineId, PostKind.Text, "Not mine"))
            )
            .Match(_ => false, _ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchTimeline_WhenTheTimelineIsUnknown(IFreshMemories memories)
        => Assert.True(
            (await new TimelinePosting(memories.Memory().Branches(), new StepClock())
                .Run(new PostToTimeline(Guid.NewGuid(), Guid.NewGuid(), PostKind.Text, "Nowhere"))
            )
            .Match(_ => false, _ => true, _ => false, _ => false)
        );
}
