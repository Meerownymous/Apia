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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_CountsEveryFollowerOfTheMember(IFreshMemories memories)
    {
        var socialGraph = new ScopedMemory(memories.Memory(), new EmptyWarps(), new SocialGraphScopes());
        var adaId = Guid.NewGuid();
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), adaId)),
            new Seed<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), adaId))
        ).Plant(socialGraph);

        Assert.Equal(
            2,
            await new FollowerCountByMember(socialGraph.Recall())
                .Run(new(adaId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOutWhomTheMemberFollows(IFreshMemories memories)
    {
        var socialGraph = new ScopedMemory(memories.Memory(), new EmptyWarps(), new SocialGraphScopes());
        var adaId = Guid.NewGuid();
        await new Seed<Follow>(new(Guid.NewGuid(), adaId, Guid.NewGuid()))
            .Plant(socialGraph);

        Assert.Equal(
            0,
            await new FollowerCountByMember(socialGraph.Recall())
                .Run(new(adaId))
        );
    }
}
