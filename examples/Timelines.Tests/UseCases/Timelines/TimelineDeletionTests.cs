using Apia.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Seeding;
using Apia;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines;
using Timelines.UseCases;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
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
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesThePhotosOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(
                postId,
                "Vienna at night",
                new PhotoOfPost(1, 2, 3)
            )
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.True(
            await memory.Entity<Blob<Photo>>(postId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesTheTagsOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(
                postId,
                "Vienna",
                new LabelsOfPost("city")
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
    [ClassData(typeof(Backends))]
    public async Task Run_RemovesThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "Vienna")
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
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsTheOtherTimelinesWithTheirPosts(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var gone = new Timeline(Guid.NewGuid(), person, "Travel");
        var kept = new Timeline(Guid.NewGuid(), person, "Reading");
        await new Scenario(
            new Seed<Timeline>(
                gone,
                new PostOfTimeline("gone")
            ),
            new Seed<Timeline>(
                kept,
                new PostOfTimeline("kept")
            )
        )
            .Plant(memory);
        await new TimelineDeletion(memory.Branches())
            .Run(new(person, gone.TimelineId));

        Assert.Equal(
            ["kept"],
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new TimelinePostsQuery(kept.TimelineId)
                )
            )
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
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new OwnedUseCase<TimelineDeletion.Wish, OneOf<Deleted, NoSuchTimeline, Stale>>(
                memory,
                wish => wish.OwnerId,
                owned => new TimelineDeletion(owned.Branches())
            )
                .Run(new(Guid.NewGuid(), travel.TimelineId))
                .Match(_ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsTheTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new OwnedUseCase<TimelineDeletion.Wish, OneOf<Deleted, NoSuchTimeline, Stale>>(
            memory,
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
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsThePosts_WhenTheTimelineBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "mine")
        )
            .Plant(memory);
        await new OwnedUseCase<TimelineDeletion.Wish, OneOf<Deleted, NoSuchTimeline, Stale>>(
            memory,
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
