using Apia;
using Apia.Memory.Branch;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.Creation;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Memory;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.SocialGraph.UseCases.Follows;

public sealed class FollowCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_MakesTheMemberAFollowerOfTheOther(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        var bob = new Member(Guid.NewGuid(), "bob");
        await new Scenario(
            new PlantableEntity<Member>(ada),
            new PlantableEntity<Member>(bob)
        ).Plant(memory);
        await new FollowCreation(
            memory.Scoped(new SocialGraphScopes())
                .Memorizing()
        ).Yield(new(ada.MemberId, bob.MemberId));

        Assert.Equal(
            [(ada.MemberId, bob.MemberId)],
            await memory.Entities<Follow>()
                .All()
                .Select(follow => (follow.FollowerId, follow.FollowedId))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AddsAFollow_WhenTheFollowedMemberFollowsBack(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        var bob = new Member(Guid.NewGuid(), "bob");
        await new Scenario(
            new PlantableEntity<Member>(ada),
            new PlantableEntity<Member>(bob)
        ).Plant(memory);
        var following = new FollowCreation(memory.Memorizing());
        await following.Yield(new(ada.MemberId, bob.MemberId));
        await following.Yield(new(bob.MemberId, ada.MemberId));

        Assert.Equal(
            2,
            await memory.Recall()
                .Projection(new CountQuery<Follow>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenNobodyHasTheId(IFreshMemories memories)
    {
        var followedId = Guid.NewGuid();

        Assert.Equal<object>(
            new NoSuch<Guid>(followedId),
            (
                await new FollowCreation(
                    memories.Memory()
                        .Memorizing()
                ).Yield(new(Guid.NewGuid(), followedId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_LeavesNoFollow_WhenNobodyHasTheId(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new FollowCreation(memory.Memorizing())
            .Yield(new(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Empty(
            await memory.Entities<Follow>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsUnacceptable_WhenMembersFollowThemselves(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        var bob = new Member(Guid.NewGuid(), "bob");
        await new Scenario(
            new PlantableEntity<Member>(ada),
            new PlantableEntity<Member>(bob)
        ).Plant(memory);

        Assert.Equal<object>(
            new Unacceptable("A member follows others."),
            (
                await new FollowCreation(memory.Memorizing())
                    .Yield(new(ada.MemberId, ada.MemberId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_LeavesNoFollow_WhenMembersFollowThemselves(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        var bob = new Member(Guid.NewGuid(), "bob");
        await new Scenario(
            new PlantableEntity<Member>(ada),
            new PlantableEntity<Member>(bob)
        ).Plant(memory);
        await new FollowCreation(memory.Memorizing())
            .Yield(new(ada.MemberId, ada.MemberId));

        Assert.Empty(
            await memory.Entities<Follow>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenTheMemberFollowsAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        var bob = new Member(Guid.NewGuid(), "bob");
        await new Scenario(
            new PlantableEntity<Member>(ada),
            new PlantableEntity<Member>(bob)
        ).Plant(memory);
        var following = new FollowCreation(memory.Memorizing());
        await following.Yield(new(ada.MemberId, bob.MemberId));

        Assert.Equal<object>(
            new Conflict("You already follow this member."),
            (
                await following.Yield(new(ada.MemberId, bob.MemberId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsOneFollow_WhenTheMemberFollowsAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        var bob = new Member(Guid.NewGuid(), "bob");
        await new Scenario(
            new PlantableEntity<Member>(ada),
            new PlantableEntity<Member>(bob)
        ).Plant(memory);
        var following = new FollowCreation(memory.Memorizing());
        await following.Yield(new(ada.MemberId, bob.MemberId));
        await following.Yield(new(ada.MemberId, bob.MemberId));

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Follow>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenTheSameFollowComesFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        var bob = new Member(Guid.NewGuid(), "bob");
        await new Scenario(
            new PlantableEntity<Member>(ada),
            new PlantableEntity<Member>(bob)
        ).Plant(memory);
        var wish = new FollowCreation.Wish(ada.MemberId, bob.MemberId);

        Assert.Equal<object>(
            new Conflict("The member or your follow changed in the meantime. Try again."),
            (
                await new FollowCreation(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () =>
                            new FollowCreation(memory.Memorizing())
                                .Yield(wish)
                    )
                ).Yield(wish)
            ).Value
        );
    }
}
