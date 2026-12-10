using Apia;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.Membership.UseCases.Members.Registration;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Branches;
using Xunit;

namespace SocialNetwork.Tests.Membership.UseCases.Members;

public sealed class MemberRegistrationTests
{
    private const int ROUNDS = 20;
    private const int RACERS = 8;

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_MakesThePersonAMember(IFreshMemories memories)
    {
        var membership = memories.Membership();
        await new MemberRegistration(membership.Branches())
            .Run(new("ada"));

        Assert.Equal(
            ["ada"],
            await membership.All<Member>()
                .Select(member => member.Username)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheMember(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var memberId = await new MemberRegistration(membership.Branches())
            .Run(new("ada"))
            .Match(member => member.MemberId, _ => Guid.Empty, _ => Guid.Empty);

        Assert.True(
            await membership.Entity<Member>(memberId)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheUsernameAsItWasSpelled_LessTheBlanksAround(IFreshMemories memories)
    {
        var membership = memories.Membership();
        await new MemberRegistration(membership.Branches())
            .Run(new(" Ada Lovelace "));

        Assert.Equal(
            ["Ada Lovelace"],
            await membership.All<Member>()
                .Select(member => member.Username)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTaken_WhenAMemberHoldsIt(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Membership()
                .Branches()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new("ada"))
                .Match(_ => false, _ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTaken_WhenAMemberHoldsItInOtherCapitals(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Membership()
                .Branches()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new("ADA"))
                .Match(_ => false, _ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTaken_WhenAMemberHoldsItWithoutTheBlanksAround(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Membership()
                .Branches()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new(" ada\t"))
                .Match(_ => false, _ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheMemberAsTheyAre_WhenAnotherAsksForTheirUsername(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var registration = new MemberRegistration(membership.Branches());
        await registration.Run(new("ada"));
        await registration.Run(new("ADA"));

        Assert.Equal(
            ["ada"],
            await membership.All<Member>()
                .Select(member => member.Username)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_TakesAUsernameThatHoldsAnotherWithin(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Membership()
                .Branches()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new("a da"))
                .Match(_ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheUsernameIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new MemberRegistration(
                memories.Membership()
                    .Branches()
            )
                .Run(new(" "))
                .Match(_ => false, _ => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoMember_WhenTheUsernameIsBlank(IFreshMemories memories)
    {
        var membership = memories.Membership();
        await new MemberRegistration(membership.Branches())
            .Run(new(" "));

        Assert.Empty(
            await membership.All<Member>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_MakesOneMember_WhenManyRaceForOneUsername(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var memberCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            var registration = new MemberRegistration(
                new CommitGatheringBranches(membership.Branches(), RACERS)
            );
            var outcomes = await Task.WhenAll(
                Enumerable.Range(0, RACERS)
                    .Select(_ =>
                        Task.Run(() => registration.Run(new($"ada-{round}")))
                    )
            );
            memberCounts.Add(
                outcomes.Count(outcome => outcome.Match(_ => true, _ => false, _ => false))
            );
        }

        Assert.Equal([1], memberCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTakenToEveryOther_WhenManyRaceForOneUsername(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var refusalCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            var registration = new MemberRegistration(
                new CommitGatheringBranches(membership.Branches(), RACERS)
            );
            var outcomes = await Task.WhenAll(
                Enumerable.Range(0, RACERS)
                    .Select(_ =>
                        Task.Run(() => registration.Run(new($"ada-{round}")))
                    )
            );
            refusalCounts.Add(
                outcomes.Count(outcome => outcome.Match(_ => false, _ => false, _ => true))
            );
        }

        Assert.Equal([RACERS - 1], refusalCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_MakesOneMember_WhenManyRaceForOneUsernameInSpellingsOfTheirOwn(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var spellings = new[] { "ada", "Ada", "ADA", "ada ", "Ada ", "ADA  ", "aDa", "adA\t" };
        var memberCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            var registration = new MemberRegistration(
                new CommitGatheringBranches(membership.Branches(), spellings.Length)
            );
            var outcomes = await Task.WhenAll(
                spellings.Select(spelling =>
                    Task.Run(() => registration.Run(new($"{round}-{spelling}")))
                )
            );
            memberCounts.Add(
                outcomes.Count(outcome => outcome.Match(_ => true, _ => false, _ => false))
            );
        }

        Assert.Equal([1], memberCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_MakesEveryoneAMember_WhenManyRaceForUsernamesOfTheirOwn(IFreshMemories memories)
    {
        var membership = memories.Membership();
        var memberCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            var registration = new MemberRegistration(
                new CommitGatheringBranches(membership.Branches(), RACERS)
            );
            var outcomes = await Task.WhenAll(
                Enumerable.Range(0, RACERS)
                    .Select(racer =>
                        Task.Run(() => registration.Run(new($"ada-{round}-{racer}")))
                    )
            );
            memberCounts.Add(
                outcomes.Count(outcome => outcome.Match(_ => true, _ => false, _ => false))
            );
        }

        Assert.Equal([RACERS], memberCounts.Distinct());
    }
}
