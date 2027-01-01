using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using OneOf;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Images;
using Timelines.UseCases.Images.ByPost;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.TaggedByOwner;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Reposting;
using Timelines.UseCases.Videos;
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
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await new TimelinesByOwner(memory.Recall())
                .Run(new(travel.OwnerId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheImagesOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(Guid.NewGuid(), imageId, "Vienna at night")
            )
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.True(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheTagsOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(
                Guid.NewGuid(),
                "Vienna",
                new BelongingTags("city")
            )
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await new TaggedPostsByOwner(memory.Recall())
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
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Vienna")
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.True(
            await new PostTagging(memory.Memorizing())
                .Run(new(travel.OwnerId, postId, "city"))
                .Match(_ => false, noSuchPost => true, _ => false, _ => false)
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
            new PlantableEntity<Timeline>(
                goneTimeline,
                new BelongingPost("gone")
            ),
            new PlantableEntity<Timeline>(
                keptTimeline,
                new BelongingPost("kept")
            )
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(person, goneTimeline.TimelineId));

        Assert.Equal(
            ["kept"],
            await memory.Aggregate(
                new PostsAndLabelsQuery(new PostsByTimelineQuery(keptTimeline.TimelineId))
            ).Select(listed => listed.Post.Text)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new TimelineDeletion(owned.Memorizing())
            ).Run(new(Guid.NewGuid(), travel.TimelineId))
                .Match(_ => false, noSuchTimeline => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);
        await memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelineDeletion(owned.Memorizing())
        ).Run(new(Guid.NewGuid(), travel.TimelineId));

        Assert.Single(
            await memory.Entities<Timeline>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsThePosts_WhenTheTimelineBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(Guid.NewGuid(), "mine")
        ).Plant(memory);
        await memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelineDeletion(owned.Memorizing())
        ).Run(new(Guid.NewGuid(), travel.TimelineId));

        Assert.Single(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheImageShownInAnotherTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(Guid.NewGuid(), imageId, "Vienna at night")
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Reading"),
                new BelongingImagePost(Guid.NewGuid(), imageId, "Again")
            )
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(person, travel.TimelineId));

        Assert.True(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsThePostShowingTheImageInAnotherTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var readingPostId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(Guid.NewGuid(), imageId, "Vienna at night")
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Reading"),
                new BelongingImagePost(readingPostId, imageId, "Again")
            )
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(person, travel.TimelineId));

        Assert.True(
            await new ImageByPost(memory.Recall())
                .Run(new(person, readingPostId))
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheImage_WhenSeveralPostsOfTheTimelineShowIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(Guid.NewGuid(), imageId, "Vienna at night"),
                new BelongingImagePost(Guid.NewGuid(), imageId, "Again")
            )
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.True(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheVideosOfThePostsInIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var videoId = Guid.NewGuid();
        await new Scenario(
            new Mp4Video(videoId, travel.OwnerId, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingVideoPost(Guid.NewGuid(), videoId, "Vienna at night")
            )
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, travel.TimelineId));

        Assert.True(
            await memory.Entities<IBlob<Video>>()
                .Entity(videoId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenAnotherTimelineShowsTheImageAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new PlantableEntity<Timeline>(reading)
        ).Plant(memory);

        Assert.True(
            await new TimelineDeletion(
                new CommitDelayingMemorizing(
                    memory.Memorizing(),
                    () =>
                        new TimelineReposting(
                            memory.Memorizing(),
                            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                        ).Run(new(person, reading.TimelineId, postId, "Again"))
                )
            ).Run(new(person, travel.TimelineId))
                .Match(_ => false, _ => false, conflict => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenTheOtherTimelineShowingTheImageIsDeletedAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(Guid.NewGuid(), imageId, "Vienna at night")
            ),
            new PlantableEntity<Timeline>(
                reading,
                new BelongingImagePost(Guid.NewGuid(), imageId, "Vienna again")
            )
        ).Plant(memory);

        Assert.True(
            await new TimelineDeletion(
                new CommitDelayingMemorizing(
                    memory.Memorizing(),
                    () =>
                        new TimelineDeletion(memory.Memorizing())
                            .Run(new(person, reading.TimelineId))
                )
            ).Run(new(person, travel.TimelineId))
                .Match(_ => false, _ => false, conflict => true)
        );
    }
}
