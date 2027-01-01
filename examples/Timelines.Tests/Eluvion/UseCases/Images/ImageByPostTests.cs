using Apia;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases.Images.ByPost;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Images;

public sealed class ImageByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_TellsTheMediaTypeOfTheImage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Sunset")
            ),
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3)
        ).Plant(memory);

        Assert.Equal(
            "image/jpeg",
            (
                await new ImageByPost(memory.Recall())
                    .Yield(new(travel.OwnerId, postId))
            ).Match(image => image.Details().MediaType, _ => "")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenThePostShowsNone(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Arrived")
        ).Plant(memory);

        Assert.Equal<object>(
            new NoSuch<Guid>(postId),
            (
                await new ImageByPost(memory.Recall())
                    .Yield(new(travel.OwnerId, postId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenThePostIsUnknown(IFreshMemories memories)
    {
        var postId = Guid.NewGuid();

        Assert.Equal<object>(
            new NoSuch<Guid>(postId),
            (
                await new ImageByPost(
                    memories.Memory()
                        .Recall()
                ).Yield(new(Guid.NewGuid(), postId))
            ).Value
        );
    }
}
