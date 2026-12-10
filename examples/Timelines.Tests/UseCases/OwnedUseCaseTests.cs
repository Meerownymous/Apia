using Apia;
using Apia.Test.Shared.Seeding;
using Timelines.Tests.Backend;
using Timelines.UseCases;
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
}
