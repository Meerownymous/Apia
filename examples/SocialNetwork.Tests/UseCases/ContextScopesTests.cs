using Apia;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Memory;
using SocialNetwork.UseCases;
using Xunit;

namespace SocialNetwork.Tests.UseCases;

public sealed class ContextScopesTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Throws_ForAnEntityOfAnotherContext(IFreshMemories memories) => await
        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            memories.Memory()
                .Scoped(new ContextScopes(typeof(Follow)))
                .NewBranch()
                .Save(new Member(Guid.NewGuid(), "ada"))
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Delete_Throws_ForAnEntityOfAnotherContext(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
        {
            var branch = memory.Scoped(new ContextScopes(typeof(Follow)))
                .NewBranch();
            await branch.Delete<Member>(ada.MemberId);
            await AssertBranch.Commits(() => branch.Commit());
        });
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_Finds_AnEntityOfAnotherContext(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);

        Assert.True(
            await memory.Scoped(new ContextScopes(typeof(Follow)))
                .Entities<Member>()
                .Entity(ada.MemberId)
                .Match(member => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_SavesAnEntityOfItsOwnContext(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var follow = new Follow(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var branch = memory.Scoped(new ContextScopes(typeof(Follow)))
            .NewBranch();
        await branch.Save(follow);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.True(
            await memory.Entities<Follow>()
                .Entity(follow.FollowId)
                .Match(follow => true, _ => false)
        );
    }
}
