using Apia;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.Creation;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Branches;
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
        var membership = memories.Membership();
        var socialGraph = memories.SocialGraph();
        var ada = new Member(Guid.NewGuid(), "ada");
        var graceId = Guid.NewGuid();
        await new Seed<Member>(ada)
            .Plant(membership);
        await new FollowCreation(membership.Recall(), socialGraph.Branches())
            .Run(new(graceId, ada.MemberId));

        Assert.Equal(
            [(graceId, ada.MemberId)],
            await socialGraph.All<Follow>()
                .Select(follow => (follow.FollowerId, follow.FollowedId))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersAlreadyFollowed_FromReadsByIdAlone(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        var creation = new FollowCreation(
            membership.Recall(),
            new QuestionForbiddingBranches(
                memories.SocialGraph()
                    .Branches()
            )
        );
        var wish = new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId);
        await creation.Run(wish);

        Assert.True(
            await creation.Run(wish)
                .Match(_ => false, _ => false, _ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheFollow_WhenTheFollowedMemberFollowsBack(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var socialGraph = memories.SocialGraph();
        var ada = new Member(Guid.NewGuid(), "ada");
        var grace = new Member(Guid.NewGuid(), "grace");
        await new Scenario(
            new Seed<Member>(ada),
            new Seed<Member>(grace)
        )
            .Plant(membership);
        var creation = new FollowCreation(membership.Recall(), socialGraph.Branches());
        await creation.Run(new(ada.MemberId, grace.MemberId));

        Assert.True(
            await creation.Run(new(grace.MemberId, ada.MemberId))
                .Match(_ => true, _ => false, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchMember_WhenNobodyHasTheId(IFreshMemories memories) =>
        Assert.True(
            await new FollowCreation(
                memories.Membership()
                    .Recall(),
                memories.SocialGraph()
                    .Branches()
            )
                .Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, _ => true, _ => false, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoFollow_WhenNobodyHasTheId(IFreshMemories memories)
    {
        var socialGraph = memories.SocialGraph();
        await new FollowCreation(
            memories.Membership()
                .Recall(),
            socialGraph.Branches()
        )
            .Run(new(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Empty(
            await socialGraph.All<Follow>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenMembersFollowThemselves(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);

        Assert.True(
            await new FollowCreation(
                membership.Recall(),
                memories.SocialGraph()
                    .Branches()
            )
                .Run(new(ada.MemberId, ada.MemberId))
                .Match(_ => false, _ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoFollow_WhenMembersFollowThemselves(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var socialGraph = memories.SocialGraph();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        await new FollowCreation(membership.Recall(), socialGraph.Branches())
            .Run(new(ada.MemberId, ada.MemberId));

        Assert.Empty(
            await socialGraph.All<Follow>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsOneFollow_WhenTheMemberFollowsAgain(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var socialGraph = memories.SocialGraph();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        var creation = new FollowCreation(membership.Recall(), socialGraph.Branches());
        var wish = new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId);
        await creation.Run(wish);
        await creation.Run(wish);

        Assert.Equal(
            1,
            await socialGraph.All<Follow>()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOneFollow_WhenOneMemberRacesToFollowAnother(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        var creations = memories.SocialGraph()
            .Branches()
            .RacingUseCase(branches => new FollowCreation(membership.Recall(), branches));
        var followCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            followCounts.Add(
                (
                    await creations.Run(
                        Enumerable.Repeat(
                            new FollowCreation.Wish(Guid.NewGuid(), ada.MemberId),
                            RACERS
                        )
                            .ToList()
                    )
                )
                    .Count(outcome => outcome.Match(_ => true, _ => false, _ => false, _ => false))
            );
        }

        Assert.Equal([1], followCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersEveryFollow_WhenManyFollowOneMemberAtOnce(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        var creations = memories.SocialGraph()
            .Branches()
            .RacingUseCase(branches => new FollowCreation(membership.Recall(), branches));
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
                )
                    .Count(outcome => outcome.Match(_ => true, _ => false, _ => false, _ => false))
            );
        }

        Assert.Equal([RACERS], followCounts.Distinct());
    }
}
