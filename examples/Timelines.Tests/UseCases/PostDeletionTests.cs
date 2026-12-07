using Apia;
using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.UseCases.DeletingPost;
using Timelines.UseCases.FindingTagged;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class PostDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesThePostFromItsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "gone").Result();
        await new PostDeletion(memory.Branches()).Run(new DeletePost(post.OwnerId, post.PostId));

        Assert.Empty(await new GivenListing(memory, timeline).ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTagsOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "gone").Result();
        await new GivenTag(memory, post, "city").Result();
        await new PostDeletion(memory.Branches()).Run(new DeletePost(post.OwnerId, post.PostId));

        Assert.Empty(await new TaggedFinding(memory.Recall()).Run(new FindTagged(post.OwnerId, "city")));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsTheOtherPostsAndTheirTags(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var clock = new StepClock();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var gone = await new GivenPost(memory, clock, timeline, PostKind.Text, "gone").Result();
        var kept = await new GivenPost(memory, clock, timeline, PostKind.Text, "kept").Result();
        await new GivenTag(memory, gone, "city").Result();
        await new GivenTag(memory, kept, "city").Result();
        await new PostDeletion(memory.Branches()).Run(new DeletePost(gone.OwnerId, gone.PostId));

        Assert.Equal(
            ["kept"],
            (await new TaggedFinding(memory.Recall()).Run(new FindTagged(kept.OwnerId, "city")))
                .Select(listed => listed.Post.Content)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "mine").Result();

        Assert.True(
            await new PostDeletion(memory.Branches())
                .Run(new DeletePost(Guid.NewGuid(), post.PostId))
                .Match(_ => false, _ => true, _ => false)
        );
    }
}
