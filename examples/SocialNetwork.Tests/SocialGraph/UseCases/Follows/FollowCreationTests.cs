using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.Creation;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Racing;
using Xunit;

namespace SocialNetwork.Tests.SocialGraph.UseCases.Follows;

public sealed class FollowCreationTests
{
    private const int ROUNDS = 20;
    private const int RACERS = 8;

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_MakesTheMemberAFollowerOfTheOther(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var socialGraph = new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes());
        var ada = new Member(Guid.NewGuid(), "ada");
        var graceId = Guid.NewGuid();
        await new Seed<Member>(ada)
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
        await new Seed<Member>(ada)
            .Plant(memory);
        var creation = new FollowCreation(
            new QuestionForbiddingMemorizing(
                new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes())
                    .Memorizing()
            )
        );
        var wish = new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId);
        await creation.Run(wish);

        Assert.True(
            await creation.Run(wish)
                .Match(_ => false, _ => false, _ => false, alreadyFollowed => true)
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
            new Seed<Member>(ada),
            new Seed<Member>(grace)
        ).Plant(memory);
        var creation = new FollowCreation(
            new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes())
                .Memorizing()
        );
        await creation.Run(new(ada.MemberId, grace.MemberId));

        Assert.True(
            await creation.Run(new(grace.MemberId, ada.MemberId))
                .Match(follow => true, _ => false, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchMember_WhenNobodyHasTheId(IFreshMemories memories) =>
        Assert.True(
            await new FollowCreation(
                new ScopedMemory(memories.Memory(), new EmptyWarps(), new SocialGraphScopes())
                    .Memorizing()
            ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchMember => true, _ => false, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoFollow_WhenNobodyHasTheId(IFreshMemories memories)
    {
        var socialGraph = new ScopedMemory(memories.Memory(), new EmptyWarps(), new SocialGraphScopes());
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
        await new Seed<Member>(ada)
            .Plant(memory);

        Assert.True(
            await new FollowCreation(
                new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes())
                    .Memorizing()
            ).Run(new(ada.MemberId, ada.MemberId))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoFollow_WhenMembersFollowThemselves(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var socialGraph = new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes());
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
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
        var socialGraph = new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes());
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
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
    public async Task Run_AnswersOneFollow_WhenOneMemberRacesToFollowAnother(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(memory);
        var creations = new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes())
            .Memorizing()
            .RacingUseCase(memorizing => new FollowCreation(memorizing));
        var followCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            followCounts.Add(
                (
                    await creations.Run(
                        Enumerable.Repeat(
                            new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId),
                            RACERS
                        ).ToList()
                    )
                ).Count(outcome => outcome.Match(follow => true, _ => false, _ => false, _ => false))
            );
        }

        Assert.Equal([1], followCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersEveryFollow_WhenManyFollowOneMemberAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(memory);
        var creations = new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes())
            .Memorizing()
            .RacingUseCase(memorizing => new FollowCreation(memorizing));
        var followCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            followCounts.Add(
                (
                    await creations.Run(
                        Enumerable.Range(0, RACERS)
                            .Select(_ => new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId))
                            .ToList()
                    )
                ).Count(outcome => outcome.Match(follow => true, _ => false, _ => false, _ => false))
            );
        }

        Assert.Equal([RACERS], followCounts.Distinct());
    }
}
