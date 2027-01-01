using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Replycate;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.Creation;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Racing;
using SocialNetwork.UseCases;
using Xunit;

namespace SocialNetwork.Tests.SocialGraph.UseCases.Follows;

public sealed class FollowCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_MakesTheMemberAFollowerOfTheOther(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var socialGraph = memory.Scoped(new SocialGraphScopes());
        var ada = new Member(Guid.NewGuid(), "ada");
        var graceId = Guid.NewGuid();
        await new PlantableEntity<Member>(ada)
            .Plant(memory);
        await new FollowCreation(socialGraph.Memorizing())
            .Run(new(graceId, ada.MemberId));

        Assert.Equal(
            [(graceId, ada.MemberId)],
            await socialGraph.Entities<Follow>()
                .All()
                .Select(follow => (follow.FollowerId, follow.FollowedId))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersAlreadyFollowed_FromReadsByIdAlone(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);
        var creation = new FollowCreation(
            new QuestionForbiddingMemorizing(
                memory.Scoped(new SocialGraphScopes())
                    .Memorizing()
            )
        );
        var wish = new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId);
        await creation.Run(wish);

        Assert.True(
            await creation.Run(wish)
                .Match(_ => false, _ => false, _ => false, alreadyFollowed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheFollow_WhenTheFollowedMemberFollowsBack(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        var grace = new Member(Guid.NewGuid(), "grace");
        await new Scenario(
            new PlantableEntity<Member>(ada),
            new PlantableEntity<Member>(grace)
        ).Plant(memory);
        var creation = new FollowCreation(
            memory.Scoped(new SocialGraphScopes())
                .Memorizing()
        );
        await creation.Run(new(ada.MemberId, grace.MemberId));

        Assert.True(
            await creation.Run(new(grace.MemberId, ada.MemberId))
                .Match(followed => true, _ => false, _ => false, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchMember_WhenNobodyHasTheId(IFreshMemories memories) =>
        Assert.True(
            await new FollowCreation(
                memories.Memory()
                    .Scoped(new SocialGraphScopes())
                    .Memorizing()
            ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchMember => true, _ => false, _ => false, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoFollow_WhenNobodyHasTheId(IFreshMemories memories)
    {
        var socialGraph = memories.Memory()
            .Scoped(new SocialGraphScopes());
        await new FollowCreation(socialGraph.Memorizing())
            .Run(new(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Empty(
            await socialGraph.Entities<Follow>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenMembersFollowThemselves(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);

        Assert.True(
            await new FollowCreation(
                memory.Scoped(new SocialGraphScopes())
                    .Memorizing()
            ).Run(new(ada.MemberId, ada.MemberId))
                .Match(_ => false, _ => false, unacceptable => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoFollow_WhenMembersFollowThemselves(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var socialGraph = memory.Scoped(new SocialGraphScopes());
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);
        await new FollowCreation(socialGraph.Memorizing())
            .Run(new(ada.MemberId, ada.MemberId));

        Assert.Empty(
            await socialGraph.Entities<Follow>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsOneFollow_WhenTheMemberFollowsAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var socialGraph = memory.Scoped(new SocialGraphScopes());
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);
        var creation = new FollowCreation(socialGraph.Memorizing());
        var wish = new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId);
        await creation.Run(wish);
        await creation.Run(wish);

        Assert.Equal(
            1,
            await socialGraph.Entities<Follow>()
                .All()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenTheOtherMemberLeavesMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);

        Assert.Equal<object>(
            new Conflict("The member or your follow changed in the meantime. Try again."),
            (
                await new FollowCreation(
                    new CommitDelayingMemorizing(
                        memory.Scoped(new SocialGraphScopes())
                            .Memorizing(),
                        () => AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Member>(ada.MemberId)))
                    )
                ).Run(new(Guid.NewGuid(), ada.MemberId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOneFollow_WhenOneMemberRacesToFollowAnother(IFreshMemories memories)
    {
        const int RACERS = 8;
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);

        Assert.Equal(
            [1],
            (
                await memory.Scoped(new SocialGraphScopes())
                    .Memorizing()
                    .RacingUseCase(memorizing => new FollowCreation(memorizing))
                    .Run(_ =>
                        Enumerable.Repeat(
                            new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId),
                            RACERS
                        ).ToList()
                    )
            ).Select(outcomes => outcomes.Count(outcome => outcome.Match(followed => true, _ => false, _ => false, _ => false, _ => false)))
                .Distinct()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersEveryFollow_WhenManyFollowOneMemberAtOnce(IFreshMemories memories)
    {
        const int RACERS = 8;
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new PlantableEntity<Member>(ada)
            .Plant(memory);

        Assert.Equal(
            [RACERS],
            (
                await memory.Scoped(new SocialGraphScopes())
                    .Memorizing()
                    .RacingUseCase(memorizing => new FollowCreation(memorizing))
                    .Run(_ =>
                        Enumerable.Range(0, RACERS)
                            .Select(_ => new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId))
                            .ToList()
                    )
            ).Select(outcomes => outcomes.Count(outcome => outcome.Match(followed => true, _ => false, _ => false, _ => false, _ => false)))
                .Distinct()
        );
    }
}
