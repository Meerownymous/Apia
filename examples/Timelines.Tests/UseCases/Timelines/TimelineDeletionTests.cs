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
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Deletion;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await new TimelinesByOwner(memory.Recall())
                .Run(new(travel.OwnerId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesThePhotosOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(
                postId,
                "Vienna at night",
                new BelongingPhoto(1, 2, 3)
            )
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.True(
            await memory.Entity<AsBlob<Photo>>(postId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheTagsOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(
                postId,
                "Vienna",
                new BelongingTags("city")
            )
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await new PostsByOwnerAndTag(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "Vienna")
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheOtherTimelinesWithTheirPosts(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var goneTimeline = new Timeline(Guid.NewGuid(), person, "Travel");
        var keptTimeline = new Timeline(Guid.NewGuid(), person, "Reading");
        await new Scenario(
            new Seed<Timeline>(
                goneTimeline,
                new BelongingPost("gone")
            ),
            new Seed<Timeline>(
                keptTimeline,
                new BelongingPost("kept")
            )
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(person, goneTimeline.TimelineId));

        Assert.Equal(
            ["kept"],
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByTimelineQuery(keptTimeline.TimelineId)
                )
            )
                .Select(listed => listed.Post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new TimelineDeletion(owned.Branches())
            )
                .Run(new(Guid.NewGuid(), travel.TimelineId))
                .Match(_ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelineDeletion(owned.Branches())
        )
            .Run(new(Guid.NewGuid(), travel.TimelineId));

        Assert.Single(
            await memory.All<Timeline>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsThePosts_WhenTheTimelineBelongsToSomeoneElse(IFreshMemories memories)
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
            owned => new TimelineDeletion(owned.Branches())
        )
            .Run(new(Guid.NewGuid(), travel.TimelineId));

        Assert.Single(
            await memory.All<Post>()
                .ToListAsync()
        );
    }
}
