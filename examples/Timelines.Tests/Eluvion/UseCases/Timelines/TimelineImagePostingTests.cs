using Apia;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases.Images.ByPost;
using Timelines.Eluvion.UseCases.Timelines.ImagePosting;
using Timelines.Tests.Memory;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Timelines;

public sealed class TimelineImagePostingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ShowsThePictureInThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);
        await new TimelineImagePosting(
            memory.Memorizing(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(new MemoryStream([1, 2, 3]))
        ).Yield(new(travel.OwnerId, travel.TimelineId, "Sunset", "image/jpeg"));
        var post = await memory.Entities<Post>()
            .All()
            .SingleAsync();
        var found = await new ImageByPost(memory.Recall())
            .Yield(new(travel.OwnerId, post.PostId));
        await using var raw = await found.Match(image => image.RawData(), _ => Task.FromResult(Stream.Null));
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal<byte>([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsUnacceptable_WhenTheMediaTypeIsNoSafeImage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);

        Assert.Equal<object>(
            new Unacceptable("An image cannot be remembered from raw data in image/svg+xml."),
            (
                await new TimelineImagePosting(
                    memory.Memorizing(),
                    () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                    new GivenContent(new MemoryStream([1]))
                ).Yield(new(travel.OwnerId, travel.TimelineId, "Logo", "image/svg+xml"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsNoPost_WhenTheMediaTypeIsNoSafeImage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);
        await new TimelineImagePosting(
            memory.Memorizing(),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            new GivenContent(new MemoryStream([1]))
        ).Yield(new(travel.OwnerId, travel.TimelineId, "Logo", "image/svg+xml"));

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }
}
