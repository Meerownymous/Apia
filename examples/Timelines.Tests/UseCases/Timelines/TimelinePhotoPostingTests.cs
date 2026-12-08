using Apia.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Seeding;
using Apia;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.UseCases.Photos.ByPost;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines.PhotoPosting;
using Timelines.UseCases.Timelines;
using Timelines.UseCases;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelinePhotoPostingTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsThePicture(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var raw = Enumerable.Range(0, 200_000)
            .Select(index => (byte)(index % 251))
            .ToArray();
        await new Seed<Timeline>(travel)
            .Plant(memory);
        var postId = await new TimelinePhotoPosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream(raw)
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night", "image/jpeg"))
            .Match(post => post.PostId, _ => Guid.Empty, _ => Guid.Empty, _ => Guid.Empty);
        var photo = await new PhotoByPost(memory.Recall())
            .Run(new(travel.OwnerId, postId))
            .Match(found => found, _ => throw new InvalidOperationException("NoSuchPhoto"));
        await using var picture = await photo.Stream();
        using var copy = new MemoryStream();
        await picture.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsTheMediaTypeOfThePicture(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        var postId = await new TimelinePhotoPosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream([1, 2, 3])
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night", "image/png"))
            .Match(post => post.PostId, _ => Guid.Empty, _ => Guid.Empty, _ => Guid.Empty);

        Assert.Equal(
            "image/png",
            await new PhotoByPost(memory.Recall())
                .Run(new(travel.OwnerId, postId))
                .Match(found => found.Details().MediaType, _ => "NoSuchPhoto")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_PostsTheCaptionIntoTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelinePhotoPosting(
            memory.Branches(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(
                new MemoryStream([1, 2, 3])
            )
        )
            .Run(new(travel.OwnerId, travel.TimelineId, "Vienna at night", "image/jpeg"));

        Assert.Equal(
            (PostKind.Photo, "Vienna at night"),
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new TimelinePostsQuery(travel.TimelineId)
                )
            )
                .Select(listed => (listed.Post.Kind, listed.Post.Content))
                .SingleAsync()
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
            await new OwnedUseCase<TimelinePhotoPosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(
                memory,
                wish => wish.OwnerId,
                owned =>
                    new TimelinePhotoPosting(
                        owned.Branches(),
                        () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                        new GivenContent(
                            new MemoryStream([1, 2, 3])
                        )
                    )
            )
                .Run(new(Guid.NewGuid(), travel.TimelineId, "Vienna at night", "image/jpeg"))
                .Match(_ => false, _ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenTheRawDataIsNoImage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelinePhotoPosting(
                memory.Branches(),
                () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
                .Run(new(travel.OwnerId, travel.TimelineId, "Ticket", "application/pdf"))
                .Match(_ => false, _ => false, _ => true, _ => false)
        );
    }
}
