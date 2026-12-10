using Apia;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Photos.ByPost;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Photos;

public sealed class PhotoByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HandsOutThePhotoOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(
                postId,
                "Vienna at night",
                new BelongingPhoto(1, 2, 3)
            )
        )
            .Plant(memory);

        Assert.Equal(
            postId,
            await new PhotoByPost(memory.Recall())
                .Run(new(travel.OwnerId, postId))
                .Match(found => found.Details().PostId, _ => Guid.Empty)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPhoto_WhenThePostBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(
                postId,
                "Vienna at night",
                new BelongingPhoto(1, 2, 3)
            )
        )
            .Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new PhotoByPost(owned.Recall())
            )
                .Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPhoto_ForAPostWithoutAPicture(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "just words")
        )
            .Plant(memory);

        Assert.True(
            await new PhotoByPost(memory.Recall())
                .Run(new(travel.OwnerId, postId))
                .Match(_ => false, _ => true)
        );
    }
}
