using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using Timelines.Tests.Memory;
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
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        ).Plant(memory);
        var repostId = (
            await new TimelineReposting(
                memory.Memorizing(),
                () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
            ).Run(new(person, reading.TimelineId, postId, "Again"))
        ).Match(
            post => post.PostId,
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted")
        );
        var image = await new ImageByPost(memory.Recall())
            .Run(new(person, repostId))
            .Match(found => found, _ => throw new InvalidOperationException("NotShown"));
        await using var raw = await image.Stream();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal(new byte[] { 1, 2, 3 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ShowsTheVideoInTheOtherTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        await new Scenario(
            new Mp4Video(videoId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingVideoPost(postId, videoId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        ).Plant(memory);
        var repostId = (
            await new TimelineReposting(
                memory.Memorizing(),
                () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
            ).Run(new(person, reading.TimelineId, postId, "Again"))
        ).Match(
            post => post.PostId,
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted")
        );
        var video = await new VideoByPost(memory.Recall())
            .Run(new(person, repostId))
            .Match(found => found, _ => throw new InvalidOperationException("NotShown"));
        await using var raw = await video.Stream();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal(new byte[] { 1, 2, 3 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_GivesTheNewPostACaptionOfItsOwn(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        ).Plant(memory);
        await new TimelineReposting(
            memory.Memorizing(),
            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
        ).Run(new(person, reading.TimelineId, postId, "Again"));

        Assert.Equal(
            ["Again"],
            await memory.Aggregate(
                new PostsAndLabelsQuery(new PostsByTimelineQuery(reading.TimelineId))
            ).Select(listed => listed.Post.Text)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(new Timeline(Guid.NewGuid(), stranger, "Reading"))
        ).Plant(memory);
        var strangerTimeline = await memory.Entities<Timeline>()
            .All()
            .SingleAsync(timeline => timeline.OwnerId == stranger);

        Assert.True(
            (
                await memory.OwnedUseCase(
                    wish => wish.OwnerId,
                    owned =>
                        new TimelineReposting(
                            owned.Memorizing(),
                            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                        )
                ).Run(new(stranger, strangerTimeline.TimelineId, postId, "Mine now"))
            ).Match(_ => false, _ => false, noSuchPost => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var strangers = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(strangers)
        ).Plant(memory);

        Assert.True(
            (
                await memory.OwnedUseCase(
                    wish => wish.OwnerId,
                    owned =>
                        new TimelineReposting(
                            owned.Memorizing(),
                            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                        )
                ).Run(new(person, strangers.TimelineId, postId, "Planted"))
            ).Match(_ => false, noSuchTimeline => true, _ => false, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenThePostShowsNoImageAndNoVideo(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingPost(postId, "just words")
            ),
            new Seed<Timeline>(reading)
        ).Plant(memory);

        Assert.True(
            await new TimelineReposting(
                memory.Memorizing(),
                () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
            ).Run(new(person, reading.TimelineId, postId, "Again"))
                .Match(_ => false, _ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenThePostIsDeletedAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        ).Plant(memory);

        Assert.True(
            await new TimelineReposting(
                new CommitDelayingMemorizing(
                    memory.Memorizing(),
                    () =>
                        new PostDeletion(memory.Memorizing())
                            .Run(new(person, postId))
                ),
                () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
            ).Run(new(person, reading.TimelineId, postId, "Again"))
                .Match(_ => false, _ => false, _ => false, _ => false, conflict => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoPost_WhenThePostIsDeletedAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        ).Plant(memory);
        await new TimelineReposting(
            new CommitDelayingMemorizing(
                memory.Memorizing(),
                () =>
                    new PostDeletion(memory.Memorizing())
                        .Run(new(person, postId))
            ),
            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
        ).Run(new(person, reading.TimelineId, postId, "Again"));

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenTheTimelineIsDeletedAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new Seed<Timeline>(reading)
        ).Plant(memory);

        Assert.True(
            await new TimelineReposting(
                new CommitDelayingMemorizing(
                    memory.Memorizing(),
                    () =>
                        new TimelineDeletion(memory.Memorizing())
                            .Run(new(person, reading.TimelineId))
                ),
                () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
            ).Run(new(person, reading.TimelineId, postId, "Again"))
                .Match(_ => false, _ => false, _ => false, _ => false, conflict => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ShowsEveryContentOfThePostInTheOtherTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var image = new PostContent(ContentKind.Image, Guid.NewGuid());
        var video = new PostContent(ContentKind.Video, Guid.NewGuid());
        await new Scenario(
            new JpegImage(image.BlobId, person, 1, 2, 3),
            new Mp4Video(video.BlobId, person, 1, 2, 3),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingShowingPost(postId, "Vienna at night", image, video)
            ),
            new Seed<Timeline>(reading)
        ).Plant(memory);
        var repostId = (
            await new TimelineReposting(
                memory.Memorizing(),
                () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
            ).Run(new(person, reading.TimelineId, postId, "Again"))
        ).Match(
            post => post.PostId,
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted"),
            _ => throw new InvalidOperationException("NotPosted")
        );

        Assert.Equal(
            [image, video],
            await memory.Entities<Post>()
                .Entity(repostId)
                .Match(
                    post => post.Contents,
                    _ => []
                )
        );
    }
}
