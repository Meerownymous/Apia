using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Seeding;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Races;
using Timelines.UseCases;
using Timelines.UseCases.Images;
using Timelines.UseCases.Images.ByPost;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.ImagePosting;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineImagePostingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsThePicture(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var raw = Enumerable.Range(0, 200_000)
            .Select(index => (byte)(index % 251))
            .ToArray();
        await new Seed<Timeline>(travel)
            .Plant(memory);
        var postId = await new TimelineImagePosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream(raw)
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night", "image/jpeg"))
            .Match(
                post => post.PostId,
                _ => throw new InvalidOperationException("NotPosted"),
                _ => throw new InvalidOperationException("NotPosted"),
                _ => throw new InvalidOperationException("NotPosted")
            );
        var image = await new ImageByPost(memory.Recall())
            .Run(new(travel.OwnerId, postId))
            .Match(found => found, _ => throw new InvalidOperationException("NoSuchImage"));
        await using var picture = await image.Stream();
        using var copy = new MemoryStream();
        await picture.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheMediaTypeOfThePicture(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        var postId = await new TimelineImagePosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream([1, 2, 3])
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night", "image/png"))
            .Match(
                post => post.PostId,
                _ => throw new InvalidOperationException("NotPosted"),
                _ => throw new InvalidOperationException("NotPosted"),
                _ => throw new InvalidOperationException("NotPosted")
            );

        Assert.Equal(
            "image/png",
            await new ImageByPost(memory.Recall())
                .Run(new(travel.OwnerId, postId))
                .Match(found => found.Details().MediaType, _ => "NoSuchImage")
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
        await new TimelineImagePosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream([1, 2, 3])
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night", "image/jpeg"));

        Assert.Equal(
            (ContentKind.Image, "Vienna at night"),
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
                    new TimelineImagePosting(
                        owned.Branches(),
                        () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                        new GivenContent(
                            new MemoryStream([1, 2, 3])
                        )
                    )
            )
                .Run(new(Guid.NewGuid(), travel.TimelineId, "Vienna at night", "image/jpeg"))
                .Match(_ => false, noSuchTimeline => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheRawDataIsNoImage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelineImagePosting(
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
    public async Task Run_LeavesNoImage_WhenTheCommitGoesStale(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelineImagePosting(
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
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night", "image/jpeg"));

        Assert.Empty(
            await memory.All<AsBlob<Image>>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenThePictureIsAnSvgThatRunsScripts(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelineImagePosting(
                memory.Branches(),
                () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
                .Run(new(travel.OwnerId, travel.TimelineId, "Sketch", "image/svg+xml"))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }
}
