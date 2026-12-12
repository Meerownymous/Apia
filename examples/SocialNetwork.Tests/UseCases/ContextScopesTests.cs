using Apia;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Backend;
using SocialNetwork.UseCases;
using Xunit;

namespace SocialNetwork.Tests.UseCases;

public sealed class ContextScopesTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Throws_ForAnEntityOfAnotherContext(IFreshMemories memories) => await
        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new ScopedMemory(
                memories.Memory(),
                new EmptyWarps(),
                new ContextScopes(typeof(Follow))
            ).Branches()
                .Branch()
                .Save(
                    new Member(Guid.NewGuid(), "ada")
                )
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Delete_Throws_ForAnEntityOfAnotherContext(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
        {
            var branch = new ScopedMemory(
                memory,
                new EmptyWarps(),
                new ContextScopes(typeof(Follow))
            ).Branches()
                .Branch();
            await branch.Delete<Member>(ada.MemberId);
            await branch.Commit();
        });
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_Finds_AnEntityOfAnotherContext(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(memory);

        Assert.True(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new ContextScopes(typeof(Follow))
            ).Entity<Member>(ada.MemberId)
                .Match(member => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_SavesAnEntityOfItsOwnContext(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var follow = new Follow(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var branch = new ScopedMemory(
            memory,
            new EmptyWarps(),
            new ContextScopes(typeof(Follow))
        ).Branches()
            .Branch();
        await branch.Save(follow);
        await branch.Commit();

        Assert.True(
            await memory.Entity<Follow>(follow.FollowId)
                .Match(follow => true, _ => false)
        );
    }
}
