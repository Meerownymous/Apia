using Apia;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Seeding;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesThePostFromItsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "gone")
        )
            .Plant(memory);
        await new PostDeletion(memory.Branches())
            .Run(new(travel.OwnerId, postId));

        Assert.Empty(
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByTimelineQuery(travel.TimelineId)
                )
            )
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheTagsOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(
                postId,
                "gone",
                new BelongingTags("city")
            )
        )
            .Plant(memory);
        await new PostDeletion(memory.Branches())
            .Run(new(travel.OwnerId, postId));

        Assert.Empty(
            await new PostsByOwnerAndTag(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesThePhotoOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(
                postId,
                "gone",
                new BelongingPhoto(1, 2, 3)
            )
        )
            .Plant(memory);
        await new PostDeletion(memory.Branches())
            .Run(new(travel.OwnerId, postId));

        Assert.True(
            await memory.Entity<AsBlob<Photo>>(postId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheOtherPostsAndTheirTags(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var gonePostId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(
                gonePostId,
                "gone",
                new BelongingTags("city")
            ),
            new BelongingPost(
                "kept",
                new BelongingTags("city")
            )
        )
            .Plant(memory);
        await new PostDeletion(memory.Branches())
            .Run(new(travel.OwnerId, gonePostId));

        Assert.Equal(
            ["kept"],
            (
                await new PostsByOwnerAndTag(memory.Recall())
                    .Run(new(travel.OwnerId, "city"))
            )
                .Select(listed => listed.Post.Content)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "mine")
        )
            .Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new PostDeletion(owned.Branches())
            )
                .Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsThePost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "mine")
        )
            .Plant(memory);
        await memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostDeletion(owned.Branches())
        )
            .Run(new(Guid.NewGuid(), postId));

        Assert.Single(
            await memory.All<Post>()
                .ToListAsync()
        );
    }
}
