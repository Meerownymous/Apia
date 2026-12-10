using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Seeding;
using Timelines.Tests.Backend;
using Timelines.Tests.Races;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Images;
using Timelines.UseCases.Images.ByPost;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Reposting;
using Timelines.UseCases.Videos;
using Timelines.UseCases.Videos.ByPost;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineRepostingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ShowsTheImageInTheOtherTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        )
            .Plant(memory);
        var repostId = (
            await new TimelineReposting(
                memory.Branches(),
                () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
            )
                .Run(new(person, reading.TimelineId, postId, "Again"))
        )
            .Match(post => post.PostId, _ => Guid.Empty, _ => Guid.Empty, _ => Guid.Empty, _ => Guid.Empty);

        Assert.Equal(
            imageId,
            await new ImageByPost(memory.Recall())
                .Run(new(person, repostId))
                .Match(found => found.Details().ImageId, _ => Guid.Empty)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ShowsTheVideoInTheOtherTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        await new Scenario(
            new Mp4Video(videoId, person, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingVideoPost(postId, videoId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        )
            .Plant(memory);
        var repostId = (
            await new TimelineReposting(
                memory.Branches(),
                () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
            )
                .Run(new(person, reading.TimelineId, postId, "Again"))
        )
            .Match(post => post.PostId, _ => Guid.Empty, _ => Guid.Empty, _ => Guid.Empty, _ => Guid.Empty);

        Assert.Equal(
            videoId,
            await new VideoByPost(memory.Recall())
                .Run(new(person, repostId))
                .Match(found => found.Details().VideoId, _ => Guid.Empty)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_GivesTheNewPostACaptionOfItsOwn(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        )
            .Plant(memory);
        await new TimelineReposting(
            memory.Branches(),
            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
        )
            .Run(new(person, reading.TimelineId, postId, "Again"));

        Assert.Equal(
            ["Again"],
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByTimelineQuery(reading.TimelineId)
                )
            )
                .Select(listed => listed.Post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), stranger, "Reading")
            )
        )
            .Plant(memory);
        var strangerTimeline = await memory.All<Timeline>()
            .SingleAsync(timeline => timeline.OwnerId == stranger);

        Assert.True(
            (
                await memory.OwnedUseCase(
                    wish => wish.OwnerId,
                    owned =>
                        new TimelineReposting(
                            owned.Branches(),
                            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                        )
                )
                    .Run(new(stranger, strangerTimeline.TimelineId, postId, "Mine now"))
            )
                .Match(_ => false, _ => false, _ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var strangers = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(strangers)
        )
            .Plant(memory);

        Assert.True(
            (
                await memory.OwnedUseCase(
                    wish => wish.OwnerId,
                    owned =>
                        new TimelineReposting(
                            owned.Branches(),
                            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                        )
                )
                    .Run(new(person, strangers.TimelineId, postId, "Planted"))
            )
                .Match(_ => false, _ => true, _ => false, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenThePostShowsNoImageAndNoVideo(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                travel,
                new BelongingPost(postId, "just words")
            ),
            new Seed<Timeline>(reading)
        )
            .Plant(memory);

        Assert.True(
            (
                await new TimelineReposting(
                    memory.Branches(),
                    () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                )
                    .Run(new(person, reading.TimelineId, postId, "Again"))
            )
                .Match(_ => false, _ => false, _ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersStale_WhenThePostIsDeletedAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        )
            .Plant(memory);

        Assert.True(
            (
                await new TimelineReposting(
                    new CommitRacingBranches(
                        memory.Branches(),
                        () =>
                            new PostDeletion(memory.Branches())
                                .Run(new(person, postId))
                    ),
                    () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                )
                    .Run(new(person, reading.TimelineId, postId, "Again"))
            )
                .Match(_ => false, _ => false, _ => false, _ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoPost_WhenThePostIsDeletedAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        )
            .Plant(memory);
        await new TimelineReposting(
            new CommitRacingBranches(
                memory.Branches(),
                () =>
                    new PostDeletion(memory.Branches())
                        .Run(new(person, postId))
            ),
            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
        )
            .Run(new(person, reading.TimelineId, postId, "Again"));

        Assert.Empty(
            await memory.All<Post>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersStale_WhenTheTimelineIsDeletedAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travel = new Timeline(Guid.NewGuid(), person, "Travel");
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        )
            .Plant(memory);

        Assert.True(
            (
                await new TimelineReposting(
                    new CommitRacingBranches(
                        memory.Branches(),
                        () =>
                            new TimelineDeletion(memory.Branches())
                                .Run(new(person, reading.TimelineId))
                    ),
                    () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                )
                    .Run(new(person, reading.TimelineId, postId, "Again"))
            )
                .Match(_ => false, _ => false, _ => false, _ => false, _ => true)
        );
    }
}
