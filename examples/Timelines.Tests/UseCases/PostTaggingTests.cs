using Apia;
using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.UseCases.TaggingPost;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class PostTaggingTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_LabelsThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Place, "Café Central").Result();
        await new GivenTag(memory, post, "coffee").Result();

        Assert.Equal(["coffee"], (await new GivenListing(memory, timeline).SingleAsync()).Labels);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsAPostWithSeveralLabels(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Place, "Café Central").Result();
        await new GivenTag(memory, post, "vienna").Result();
        await new GivenTag(memory, post, "coffee").Result();

        Assert.Equal(["coffee", "vienna"], (await new GivenListing(memory, timeline).SingleAsync()).Labels);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsOneTag_WhenTheSameLabelComesAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Place, "Café Central").Result();
        await new GivenTag(memory, post, "coffee").Result();
        await new GivenTag(memory, post, "coffee").Result();

        Assert.Equal(["coffee"], (await new GivenListing(memory, timeline).SingleAsync()).Labels);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "Mine").Result();

        Assert.True(
            await new PostTagging(memory.Branches())
                .Run(new TagPost(Guid.NewGuid(), post.PostId, "stolen"))
                .Match(_ => false, _ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenTheLabelIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "Mine").Result();

        Assert.True(
            await new PostTagging(memory.Branches())
                .Run(new TagPost(post.OwnerId, post.PostId, " "))
                .Match(_ => false, _ => false, _ => true, _ => false)
        );
    }
}
