using Apia;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Images;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;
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
    public async Task Run_ShowsTheImageOfThePerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            )
        )
            .Plant(memory);

        Assert.True(
            await new OwnedUseCase<Guid, bool>(
                memory,
                _ => travel.OwnerId,
                owned =>
                    new AsUseCase<Guid, bool>(imageId =>
                        owned.Recall()
                            .Entity<AsBlob<Image>>(imageId)
                            .Match(_ => true, _ => false)
                    )
            )
                .Run(imageId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HidesTheImageOfAnotherPerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            )
        )
            .Plant(memory);

        Assert.False(
            await new OwnedUseCase<Guid, bool>(
                memory,
                _ => Guid.NewGuid(),
                owned =>
                    new AsUseCase<Guid, bool>(imageId =>
                        owned.Recall()
                            .Entity<AsBlob<Image>>(imageId)
                            .Match(_ => true, _ => false)
                    )
            )
                .Run(imageId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesToDeleteTheImageOfAnotherPerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        await new Scenario(
            new JpegImage(imageId, travel.OwnerId, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingImagePost(postId, imageId, "Vienna at night")
            )
        )
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await new OwnedUseCase<Guid, bool>(
                    memory,
                    _ => Guid.NewGuid(),
                    owned =>
                        new AsUseCase<Guid, bool>(async imageId =>
                        {
                            await owned.Branches()
                                .Branch()
                                .Delete<AsBlob<Image>>(imageId);
                            return true;
                        })
                )
                    .Run(imageId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HidesTheVideoOfAnotherPerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        await new Scenario(
            new Mp4Video(videoId, travel.OwnerId, 1, 2, 3),
            new Seed<Timeline>(
                travel,
                new BelongingVideoPost(postId, videoId, "Vienna at night")
            )
        )
            .Plant(memory);

        Assert.False(
            await new OwnedUseCase<Guid, bool>(
                memory,
                _ => Guid.NewGuid(),
                owned =>
                    new AsUseCase<Guid, bool>(id =>
                        owned.Recall()
                            .Entity<AsBlob<Video>>(id)
                            .Match(_ => true, _ => false)
                    )
            )
                .Run(videoId)
        );
    }
}
