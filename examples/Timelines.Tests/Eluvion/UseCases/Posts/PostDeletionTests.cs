using Apia;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases;
using Timelines.Eluvion.UseCases.Posts.Deletion;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Posts;

public sealed class PostDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ForgetsThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Coast", new BelongingTags("sea", "sun"))
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, postId));

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ForgetsItsTags(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Coast", new BelongingTags("sea", "sun"))
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, postId));

        Assert.Empty(
            await memory.Entities<Tag>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsAnImage_WhenAnotherPostShowsIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Sunset"),
                new BelongingImagePost(Guid.NewGuid(), imageId, "Sunset again")
            ),
            new JpegImage(imageId, travel.OwnerId, 1)
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, postId));

        Assert.True(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(image => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ForgetsTheImage_WhenNoOtherPostShowsIt(IFreshMemories memories)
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
            new JpegImage(imageId, travel.OwnerId, 1)
        ).Plant(memory);
        await new PostDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, postId));

        Assert.False(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(image => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenThePostBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Mine")
        ).Plant(memory);

        Assert.Equal<object>(
            new NoSuch<Guid>(postId),
            (
                await memory.OwnedUseCase(
                    wish => wish.OwnerId,
                    owned => new PostDeletion(owned.Memorizing())
                ).Yield(new(Guid.NewGuid(), postId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenThePostIsDeletedMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Coast")
        ).Plant(memory);

        Assert.Equal<object>(
            new Conflict("The post or its images and videos changed in the meantime. Try again."),
            (
                await new PostDeletion(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () => AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(postId)))
                    )
                ).Yield(new(travel.OwnerId, postId))
            ).Value
        );
    }
}
