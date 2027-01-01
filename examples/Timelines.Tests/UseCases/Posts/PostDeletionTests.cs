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
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.TaggedByOwner;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.Reposting;
using Timelines.UseCases.Videos;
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
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "gone")
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, postId));

        Assert.Empty(
            await memory.Aggregate(
                new PostsAndLabelsQuery(new PostsByTimelineQuery(travel.TimelineId))
            ).ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheTagsOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(
                postId,
                "gone",
                new BelongingTags("city")
            )
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, postId));

        Assert.Empty(
            await new TaggedPostsByOwner(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheImageOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "gone")
            )
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, postId));

        Assert.True(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheOtherPostsAndTheirTags(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var gonePostId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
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
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, gonePostId));

        Assert.Equal(
            ["kept"],
            (
                await new TaggedPostsByOwner(memory.Recall())
                    .Run(new(travel.OwnerId, "city"))
            ).Select(listed => listed.Post.Text)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
            new BelongingPost(postId, "mine")
        ).Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new PostDeletion(owned.Memorizing())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, noSuchPost => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsThePost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
            new BelongingPost(postId, "mine")
        ).Plant(memory);
        await memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostDeletion(owned.Memorizing())
        ).Run(new(Guid.NewGuid(), postId));

        Assert.Single(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheImage_WhenAnotherPostShowsIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travelPostId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(travelPostId, imageId, "Vienna at night")
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Reading"),
                new BelongingImagePost(Guid.NewGuid(), imageId, "Again")
            )
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Run(new(person, travelPostId));

        Assert.True(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheImage_WhenTheLastPostShowingItGoes(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var travelPostId = Guid.NewGuid();
        var readingPostId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(travelPostId, imageId, "Vienna at night")
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Reading"),
                new BelongingImagePost(readingPostId, imageId, "Again")
            )
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Run(new(person, travelPostId));
        await new PostDeletion(memory.Memorizing())
            .Run(new(person, readingPostId));

        Assert.True(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheVideoOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        await new Scenario(
            new Mp4Video(videoId, travel.OwnerId, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingVideoPost(postId, videoId, "Vienna at night")
            )
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Run(new(travel.OwnerId, postId));

        Assert.True(
            await memory.Entities<IBlob<Video>>()
                .Entity(videoId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenAnotherPostShowsTheImageAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new PlantableEntity<Timeline>(reading)
        ).Plant(memory);

        Assert.True(
            await new PostDeletion(
                new CommitDelayingMemorizing(
                    memory.Memorizing(),
                    () =>
                        new TimelineReposting(
                            memory.Memorizing(),
                            () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                        ).Run(new(person, reading.TimelineId, postId, "Again"))
                )
            ).Run(new(person, postId))
                .Match(_ => false, _ => false, conflict => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheImage_WhenAnotherPostShowsItAtTheSameMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var reading = new Timeline(Guid.NewGuid(), person, "Reading");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingImagePost(postId, imageId, "Vienna at night")
            ),
            new PlantableEntity<Timeline>(reading)
        ).Plant(memory);
        await new PostDeletion(
            new CommitDelayingMemorizing(
                memory.Memorizing(),
                () =>
                    new TimelineReposting(
                        memory.Memorizing(),
                        () => new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)
                    ).Run(new(person, reading.TimelineId, postId, "Again"))
            )
        ).Run(new(person, postId));

        Assert.True(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesEveryContentOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, person, 1, 2, 3),
            new Mp4Video(videoId, person, 1, 2, 3),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingShowingPost(
                    postId,
                    "Vienna at night",
                    new PostContent(ContentKind.Image, imageId),
                    new PostContent(ContentKind.Video, videoId)
                )
            )
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Run(new(person, postId));
        var imageGone = await memory.Entities<IBlob<Image>>()
            .Entity(imageId)
            .Match(_ => false, notFound => true);

        Assert.Equal(
            (true, true),
            (
                imageGone,
                await memory.Entities<IBlob<Video>>()
                    .Entity(videoId)
                    .Match(_ => false, notFound => true)
            )
        );
    }
}
