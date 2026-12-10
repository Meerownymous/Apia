using Apia;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Members.FollowerCount;
using SocialNetwork.SocialGraph.UseCases.Members.Following;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Branches;
using Xunit;

namespace SocialNetwork.Tests.SocialGraph.UseCases.Members;

public sealed class MemberFollowingTests
{
    private const int ROUNDS = 20;
    private const int RACERS = 8;

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_MakesTheMemberAFollower(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var socialGraph = memories.SocialGraph();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        await new MemberFollowing(membership.Recall(), socialGraph.Branches())
            .Run(new(Guid.NewGuid(), ada.MemberId));

        Assert.Equal(
            1,
            await new FollowerCountByMember(socialGraph.Recall())
                .Run(new(ada.MemberId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersAlreadyFollowed_WhenTheMemberFollowsAgain(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        var following = new MemberFollowing(
            membership.Recall(),
            new QueryForbiddingBranches(
                memories.SocialGraph()
                    .Branches()
            )
        );
        var wish = new MemberFollowing.Wish(Guid.NewGuid(), ada.MemberId);
        await following.Run(wish);

        Assert.True(
            await following.Run(wish)
                .Match(_ => false, _ => false, _ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LetsTwoMembersFollowEachOther(IFreshMemories memories)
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
        var following = new MemberFollowing(membership.Recall(), socialGraph.Branches());
        await following.Run(new(ada.MemberId, grace.MemberId));

        Assert.True(
            await following.Run(new(grace.MemberId, ada.MemberId))
                .Match(_ => true, _ => false, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchMember_WhenNobodyHasTheId(IFreshMemories memories) =>
        Assert.True(
            await new MemberFollowing(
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
        await new MemberFollowing(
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
            await new MemberFollowing(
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
        await new MemberFollowing(membership.Recall(), socialGraph.Branches())
            .Run(new(ada.MemberId, ada.MemberId));

        Assert.Empty(
            await socialGraph.All<Follow>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsOneFollow_WhenOneMemberRacesToFollowAnother(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var socialGraph = memories.SocialGraph();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        var followCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            var following = new MemberFollowing(
                membership.Recall(),
                new CommitGatheringBranches(socialGraph.Branches(), RACERS)
            );
            var wish = new MemberFollowing.Wish(Guid.NewGuid(), ada.MemberId);
            var outcomes = await Task.WhenAll(
                Enumerable.Range(0, RACERS)
                    .Select(_ =>
                        Task.Run(() => following.Run(wish))
                    )
            );
            followCounts.Add(
                outcomes.Count(outcome => outcome.Match(_ => true, _ => false, _ => false, _ => false))
            );
        }

        Assert.Equal([1], followCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LetsEveryoneFollow_WhenManyFollowOneMemberAtOnce(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var socialGraph = memories.SocialGraph();
        var ada = new Member(Guid.NewGuid(), "ada");
        await new Seed<Member>(ada)
            .Plant(membership);
        var followCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            var following = new MemberFollowing(
                membership.Recall(),
                new CommitGatheringBranches(socialGraph.Branches(), RACERS)
            );
            var outcomes = await Task.WhenAll(
                Enumerable.Range(0, RACERS)
                    .Select(_ =>
                        Task.Run(() => following.Run(new(Guid.NewGuid(), ada.MemberId)))
                    )
            );
            followCounts.Add(
                outcomes.Count(outcome => outcome.Match(_ => true, _ => false, _ => false, _ => false))
            );
        }

        Assert.Equal([RACERS], followCounts.Distinct());
    }
}
