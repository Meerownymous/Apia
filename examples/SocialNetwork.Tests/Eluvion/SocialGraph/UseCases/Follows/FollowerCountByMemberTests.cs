using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.UseCase;
using SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.CountByMember;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Memory;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.SocialGraph.UseCases.Follows;

public sealed class FollowerCountByMemberTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_CountsEveryFollowerOfTheMember(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Follow>(new Follow(Guid.NewGuid(), Guid.NewGuid(), adaId)),
            new PlantableEntity<Follow>(new Follow(Guid.NewGuid(), Guid.NewGuid(), adaId)),
            new PlantableEntity<Follow>(new Follow(Guid.NewGuid(), adaId, Guid.NewGuid()))
        ).Plant(memory);

        Assert.Equal(
            2,
            await new FollowerCountByMember(memory.Recall())
                .Yield(new(adaId))
        );
    }
}
