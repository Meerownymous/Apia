using Apia.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Seeding;
using Apia;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;
using Timelines.UseCases;
using Xunit;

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
                new PostsAndLabelsQuery(
                    new TimelinePostsQuery(travel.TimelineId)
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
            await new PostsByOwnerAndTag(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesThePhotoOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(
                postId,
                "gone",
                new PhotoOfPost(1, 2, 3)
            )
        )
            .Plant(memory);
        await new PostDeletion(memory.Branches())
            .Run(new(travel.OwnerId, postId));

        Assert.True(
            await memory.Entity<Blob<Photo>>(postId)
                .Match(_ => false, _ => true)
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
                await new PostsByOwnerAndTag(memory.Recall())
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
            await new OwnedUseCase<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(
                memory,
                wish => wish.OwnerId,
                owned => new PostDeletion(owned.Branches())
            )
                .Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsThePost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "mine")
        )
            .Plant(memory);
        await new OwnedUseCase<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(
            memory,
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
