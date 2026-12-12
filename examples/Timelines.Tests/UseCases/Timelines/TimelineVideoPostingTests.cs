using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Seeding;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Races;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.VideoPosting;
using Timelines.UseCases.Videos;
using Timelines.UseCases.Videos.ByPost;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineVideoPostingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheFootage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var raw = Enumerable.Range(0, 200_000)
            .Select(index => (byte)(index % 251))
            .ToArray();
        await new Seed<Timeline>(travel)
            .Plant(memory);
        var postId = await new TimelineVideoPosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream(raw)
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night, filmed", "video/mp4"))
            .Match(
                post => post.PostId,
                _ => throw new InvalidOperationException("NotPosted"),
                _ => throw new InvalidOperationException("NotPosted"),
                _ => throw new InvalidOperationException("NotPosted")
            );
        var video = await new VideoByPost(memory.Recall())
            .Run(new(travel.OwnerId, postId))
            .Match(found => found, _ => throw new InvalidOperationException("NoSuchVideo"));
        await using var footage = await video.Stream();
        using var copy = new MemoryStream();
        await footage.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheMediaTypeOfTheFootage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        var postId = await new TimelineVideoPosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream([1, 2, 3])
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night, filmed", "video/webm"))
            .Match(
                post => post.PostId,
                _ => throw new InvalidOperationException("NotPosted"),
                _ => throw new InvalidOperationException("NotPosted"),
                _ => throw new InvalidOperationException("NotPosted")
            );

        Assert.Equal(
            "video/webm",
            await new VideoByPost(memory.Recall())
                .Run(new(travel.OwnerId, postId))
                .Match(found => found.Details().MediaType, _ => "NoSuchVideo")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PostsTheCaptionIntoTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelineVideoPosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream([1, 2, 3])
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night, filmed", "video/mp4"));

        Assert.Equal(
            (ContentKind.Video, "Vienna at night, filmed"),
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByTimelineQuery(travel.TimelineId)
                )
            )
                .Select(listed => (listed.Post.Contents.Single().Kind, listed.Post.Text))
                .SingleAsync()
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
                owned =>
                    new TimelineVideoPosting(
                        owned.Branches(),
                        () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                        new GivenContent(
                            new MemoryStream([1, 2, 3])
                        )
                    )
            )
                .Run(new(Guid.NewGuid(), travel.TimelineId, "Vienna at night, filmed", "video/mp4"))
                .Match(_ => false, noSuchTimeline => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheRawDataIsNoVideo(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelineVideoPosting(
                memory.Branches(),
                () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
                .Run(new(travel.OwnerId, travel.TimelineId, "Ticket", "application/pdf"))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoVideo_WhenTheCommitGoesStale(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelineVideoPosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new WorkPrecededContent(
                () =>
                    new TimelineDeletion(memory.Branches())
                        .Run(new(travel.OwnerId, travel.TimelineId)),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night, filmed", "video/mp4"));

        Assert.Empty(
            await memory.All<AsBlob<Video>>()
                .ToListAsync()
        );
    }
}
