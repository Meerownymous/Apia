using Apia;
using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.UseCases.ListingTimeline;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class TimelineListingTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsThePostsNewestFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var clock = new StepClock();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        await new GivenPost(memory, clock, timeline, PostKind.Text, "first").Result();
        await new GivenPost(memory, clock, timeline, PostKind.Text, "second").Result();
        await new GivenPost(memory, clock, timeline, PostKind.Text, "third").Result();

        Assert.Equal(
            ["third", "second", "first"],
            await new GivenListing(memory, timeline).Select(listed => listed.Post.Content).ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsNothing_WhenTheTimelineHoldsNoPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();

        Assert.Empty(await new GivenListing(memory, timeline).ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_ListsOnlyThePostsOfThatTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var clock = new StepClock();
        var person = Guid.NewGuid();
        var travel = await new GivenTimeline(memory, person, "Travel").Result();
        var reading = await new GivenTimeline(memory, person, "Reading").Result();
        await new GivenPost(memory, clock, travel, PostKind.Place, "Vienna").Result();
        await new GivenPost(memory, clock, reading, PostKind.Link, "https://example.org").Result();

        Assert.Equal(
            ["Vienna"],
            await new GivenListing(memory, travel).Select(listed => listed.Post.Content).ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();

        Assert.True(
            await new TimelineListing(memory.Recall())
                .Run(new ListTimeline(Guid.NewGuid(), timeline.TimelineId))
                .Match(_ => false, _ => true)
        );
    }
}
