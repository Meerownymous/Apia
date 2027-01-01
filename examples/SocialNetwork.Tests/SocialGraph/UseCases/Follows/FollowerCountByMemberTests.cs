using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using SocialNetwork.SocialGraph;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;
using SocialNetwork.Tests.Memory;
using Xunit;

namespace SocialNetwork.Tests.SocialGraph.UseCases.Follows;

public sealed class FollowerCountByMemberTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_CountsEveryFollowerOfTheMember(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), adaId)),
            new PlantableEntity<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), adaId))
        ).Plant(memory);

        Assert.Equal(
            2,
            await new FollowerCountByMember(
                memory.Scoped(new SocialGraphScopes())
                    .Recall()
            ).Run(new(adaId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOutWhomTheMemberFollows(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        await new PlantableEntity<Follow>(new(Guid.NewGuid(), adaId, Guid.NewGuid()))
            .Plant(memory);

        Assert.Equal(
            0,
            await new FollowerCountByMember(
                memory.Scoped(new SocialGraphScopes())
                    .Recall()
            ).Run(new(adaId))
        );
    }
}
