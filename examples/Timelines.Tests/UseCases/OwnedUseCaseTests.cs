using Apia;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class OwnedUseCaseTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ShowsTheTimelineOfThePerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new OwnedUseCase<Guid, bool>(
                memory,
                _ => travel.OwnerId,
                owned =>
                    new AsUseCase<Guid, bool>(timelineId =>
                        owned.Recall()
                            .Entity<Timeline>(timelineId)
                            .Match(_ => true, _ => false)
                    )
            )
                .Run(travel.TimelineId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HidesTheTimelineOfAnotherPerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.False(
            await new OwnedUseCase<Guid, bool>(
                memory,
                _ => Guid.NewGuid(),
                owned =>
                    new AsUseCase<Guid, bool>(timelineId =>
                        owned.Recall()
                            .Entity<Timeline>(timelineId)
                            .Match(_ => true, _ => false)
                    )
            )
                .Run(travel.TimelineId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesToSaveATimelineOfAnotherPerson(IFreshMemories memories)
    {
        var memory = memories.Memory();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await new OwnedUseCase<Timeline, bool>(
                    memory,
                    _ => Guid.NewGuid(),
                    owned =>
                        new AsUseCase<Timeline, bool>(async timeline =>
                        {
                            await owned.Branches()
                                .Branch()
                                .Save(timeline);
                            return true;
                        })
                )
                    .Run(
                        new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel")
                    )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ShowsThePhotoOfThePerson(IFreshMemories memories)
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
            await new OwnedUseCase<Guid, bool>(
                memory,
                _ => travel.OwnerId,
                owned =>
                    new AsUseCase<Guid, bool>(photoId =>
                        owned.Recall()
                            .Entity<AsBlob<Photo>>(photoId)
                            .Match(_ => true, _ => false)
                    )
            )
                .Run(postId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HidesThePhotoOfAnotherPerson(IFreshMemories memories)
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

        Assert.False(
            await new OwnedUseCase<Guid, bool>(
                memory,
                _ => Guid.NewGuid(),
                owned =>
                    new AsUseCase<Guid, bool>(photoId =>
                        owned.Recall()
                            .Entity<AsBlob<Photo>>(photoId)
                            .Match(_ => true, _ => false)
                    )
            )
                .Run(postId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesToDeleteThePhotoOfAnotherPerson(IFreshMemories memories)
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

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await new OwnedUseCase<Guid, bool>(
                    memory,
                    _ => Guid.NewGuid(),
                    owned =>
                        new AsUseCase<Guid, bool>(async photoId =>
                        {
                            await owned.Branches()
                                .Branch()
                                .Delete<AsBlob<Photo>>(photoId);
                            return true;
                        })
                )
                    .Run(postId)
        );
    }
}
