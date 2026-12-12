using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using SocialNetwork.SocialGraph;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;
using SocialNetwork.Tests.Backend;
using Xunit;

namespace SocialNetwork.Tests.SocialGraph.UseCases.Follows;

public sealed class FollowerCountByMemberTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesAndWarpsBundle))]
    public async Task Run_CountsEveryFollowerOfTheMember(IFreshMemories memories, IWarps warps)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), adaId)),
            new Seed<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), adaId))
        ).Plant(memory);

        Assert.Equal(
            2,
            await new FollowerCountByMember(
                new ScopedMemory(memory, warps, new SocialGraphScopes())
                    .Recall()
            ).Run(new(adaId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesAndWarpsBundle))]
    public async Task Run_LeavesOutWhomTheMemberFollows(IFreshMemories memories, IWarps warps)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        await new Seed<Follow>(new(Guid.NewGuid(), adaId, Guid.NewGuid()))
            .Plant(memory);

        Assert.Equal(
            0,
            await new FollowerCountByMember(
                new ScopedMemory(memory, warps, new SocialGraphScopes())
                    .Recall()
            ).Run(new(adaId))
        );
    }
}
