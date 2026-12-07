using Apia;
using Apia.Seeding;
using Xunit;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts.PostDeletion;
using Timelines.UseCases.Posts.Shared;
using Timelines.UseCases.Posts.TaggedPostListing;
using Timelines.UseCases.Timelines.Data;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesThePostFromItsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "gone")
        )
            .Plant(memory);
        await new PostDeletion(memory.Branches())
            .Run(new(travel.OwnerId, postId));

        Assert.Empty(
            await memory.Aggregate(
                new ListedPosts(
                    new TimelinePosts(travel.TimelineId)
                )
            )
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTagsOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(
                postId,
                "gone",
                new LabelsOfPost("city")
            )
        )
            .Plant(memory);
        await new PostDeletion(memory.Branches())
            .Run(new(travel.OwnerId, postId));

        Assert.Empty(
            await new TaggedPostListing(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsTheOtherPostsAndTheirTags(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var gone = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(
                gone,
                "gone",
                new LabelsOfPost("city")
            ),
            new PostOfTimeline(
                "kept",
                new LabelsOfPost("city")
            )
        )
            .Plant(memory);
        await new PostDeletion(memory.Branches())
            .Run(new(travel.OwnerId, gone));

        Assert.Equal(
            ["kept"],
            (
                await new TaggedPostListing(memory.Recall())
                    .Run(new(travel.OwnerId, "city"))
            )
                .Select(listed => listed.Post.Content)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "mine")
        )
            .Plant(memory);

        Assert.True(
            await new PostDeletion(memory.Branches())
                .Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, _ => true, _ => false)
        );
    }
}
