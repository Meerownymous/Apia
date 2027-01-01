using Apia;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using OneOf;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;
using Timelines.UseCases.Videos.ByPost;
using Xunit;

namespace Timelines.Tests.UseCases.Videos;

public sealed class VideoByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HandsOutTheVideoOfThePost(IFreshMemories memories)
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
        var video = await new VideoByPost(memory.Recall())
            .Run(new(travel.OwnerId, postId))
            .Match(found => found, _ => throw new InvalidOperationException("NotShown"));
        await using var raw = await video.RawData();
        using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);

        Assert.Equal(new byte[] { 1, 2, 3 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchVideo_WhenThePostBelongsToSomeoneElse(IFreshMemories memories)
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
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new VideoByPost(owned.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, noSuchVideo => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchVideo_ForAPostWithoutFootage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "just words")
        ).Plant(memory);

        Assert.True(
            await new VideoByPost(memory.Recall())
                .Run(new(travel.OwnerId, postId))
                .Match(_ => false, noSuchVideo => true)
        );
    }
}
