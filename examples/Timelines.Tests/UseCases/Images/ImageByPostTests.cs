using Apia;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using OneOf;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Images;
using Timelines.UseCases.Images.ByPost;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Images;

public sealed class ImageByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HandsOutTheImageOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            )
        ).Plant(memory);
        var image = await new ImageByPost(memory.Recall())
            .Run(new(travel.OwnerId, postId))
            .Match(found => found, _ => throw new InvalidOperationException("NotShown"));
        await using var raw = await image.RawData();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal(new byte[] { 1, 2, 3 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchImage_WhenThePostBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3),
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            )
        ).Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new ImageByPost(owned.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, noSuchImage => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchImage_ForAPostWithoutAPicture(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "just words")
        ).Plant(memory);

        Assert.True(
            await new ImageByPost(memory.Recall())
                .Run(new(travel.OwnerId, postId))
                .Match(_ => false, noSuchImage => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchImage_ForAPostShowingAVideo(IFreshMemories memories)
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

        Assert.True(
            await new ImageByPost(memory.Recall())
                .Run(new(travel.OwnerId, postId))
                .Match(_ => false, noSuchImage => true)
        );
    }
}
