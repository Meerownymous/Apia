using Apia;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using SocialNetwork.Membership;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.Membership.UseCases.Members.Registration;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Racing;
using Xunit;

namespace SocialNetwork.Tests.Membership.UseCases.Members;

public sealed class MemberRegistrationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_MakesThePersonAMember(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        await new MemberRegistration(membership.Memorizing())
            .Run(new("ada"));

        Assert.Equal(
            ["ada"],
            await membership.Entities<Member>()
                .All()
                .Select(member => member.Username)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheMember(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        var memberId = await new MemberRegistration(membership.Memorizing())
            .Run(new("ada"))
            .Match(member => member.MemberId, _ => Guid.Empty, _ => Guid.Empty);

        Assert.True(
            await membership.Entities<Member>()
                .Entity(memberId)
                .Match(member => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheUsernameAsItWasSpelled_LessTheBlanksAround(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        await new MemberRegistration(membership.Memorizing())
            .Run(new(" Ada Lovelace "));

        Assert.Equal(
            ["Ada Lovelace"],
            await membership.Entities<Member>()
                .All()
                .Select(member => member.Username)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTaken_WhenAMemberHoldsIt(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Memory()
                .Scoped(new MembershipScopes())
                .Memorizing()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new("ada"))
                .Match(_ => false, _ => false, usernameTaken => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTaken_WhenAMemberHoldsItInOtherCapitals(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Memory()
                .Scoped(new MembershipScopes())
                .Memorizing()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new("ADA"))
                .Match(_ => false, _ => false, usernameTaken => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTaken_WhenAMemberHoldsItInOtherCapitalsOfAnotherAlphabet(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Memory()
                .Scoped(new MembershipScopes())
                .Memorizing()
        );
        await registration.Run(new("νίκος"));

        Assert.True(
            await registration.Run(new("ΝΊΚΟΣ"))
                .Match(_ => false, _ => false, usernameTaken => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTaken_WhenAMemberHoldsItWithoutTheBlanksAround(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Memory()
                .Scoped(new MembershipScopes())
                .Memorizing()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new(" ada\t"))
                .Match(_ => false, _ => false, usernameTaken => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheMemberAsTheyAre_WhenAnotherAsksForTheirUsername(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        var registration = new MemberRegistration(membership.Memorizing());
        await registration.Run(new("ada"));
        await registration.Run(new("ADA"));

        Assert.Equal(
            ["ada"],
            await membership.Entities<Member>()
                .All()
                .Select(member => member.Username)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_TellsUsernamesApartByTheBlanksWithin(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Memory()
                .Scoped(new MembershipScopes())
                .Memorizing()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new("a da"))
                .Match(registered => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheUsernameIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new MemberRegistration(
                memories.Memory()
                    .Scoped(new MembershipScopes())
                    .Memorizing()
            ).Run(new(" "))
                .Match(_ => false, unacceptable => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoMember_WhenTheUsernameIsBlank(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        await new MemberRegistration(membership.Memorizing())
            .Run(new(" "));

        Assert.Empty(
            await membership.Entities<Member>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOneMember_WhenManyRaceForOneUsername(IFreshMemories memories)
    {
        const int RACERS = 8;

        Assert.Equal(
            [1],
            (
                await memories.Memory()
                    .Scoped(new MembershipScopes())
                    .Memorizing()
                    .RacingUseCase(memorizing => new MemberRegistration(memorizing))
                    .Run(round =>
                        Enumerable.Repeat(
                            new MemberRegistration.Wish($"ada-{round}"),
                            RACERS
                        ).ToList()
                    )
            ).Select(outcomes => outcomes.Count(outcome => outcome.Match(registered => true, _ => false, _ => false)))
                .Distinct()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTakenToEveryOther_WhenManyRaceForOneUsername(IFreshMemories memories)
    {
        const int RACERS = 8;

        Assert.Equal(
            [RACERS - 1],
            (
                await memories.Memory()
                    .Scoped(new MembershipScopes())
                    .Memorizing()
                    .RacingUseCase(memorizing => new MemberRegistration(memorizing))
                    .Run(round =>
                        Enumerable.Repeat(
                            new MemberRegistration.Wish($"ada-{round}"),
                            RACERS
                        ).ToList()
                    )
            ).Select(outcomes => outcomes.Count(outcome => outcome.Match(_ => false, _ => false, usernameTaken => true)))
                .Distinct()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOneMember_WhenManyRaceForOneUsernameInDifferentSpellings(IFreshMemories memories) =>
        Assert.Equal(
            [1],
            (
                await memories.Memory()
                    .Scoped(new MembershipScopes())
                    .Memorizing()
                    .RacingUseCase(memorizing => new MemberRegistration(memorizing))
                    .Run(round =>
                        [
                            new($"ada-{round}"),
                            new($"ADA-{round}"),
                            new($" Ada-{round}"),
                            new($"aDa-{round} ")
                        ]
                    )
            ).Select(outcomes => outcomes.Count(outcome => outcome.Match(registered => true, _ => false, _ => false)))
                .Distinct()
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheMemberItAnswers_WhenManyRaceForOneUsernameInDifferentSpellings(IFreshMemories memories)
    {
        Func<int, IReadOnlyCollection<MemberRegistration.Wish>> roundAsWishes = round =>
            [
                new($"ada-{round}"),
                new($"ADA-{round}"),
                new($" Ada-{round}"),
                new($"aDa-{round} ")
            ];
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        var outcomes = await membership.Memorizing()
            .RacingUseCase(memorizing => new MemberRegistration(memorizing))
            .Run(roundAsWishes);

        Assert.Equal(
            outcomes
                .SelectMany((answers, round) =>
                    answers.Zip(
                        roundAsWishes(round)
                    )
                ).SelectMany(raced =>
                    raced.First.Match<Member[]>(
                        registered => [new Member(registered.MemberId, raced.Second.Username.Trim())],
                        _ => [],
                        _ => []
                    )
                ).OrderBy(member => member.Username),
            await membership.Entities<Member>()
                .All()
                .OrderBy(member => member.Username)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersEveryMember_WhenManyRegisterDistinctUsernamesAtOnce(IFreshMemories memories)
    {
        const int RACERS = 8;

        Assert.Equal(
            [RACERS],
            (
                await memories.Memory()
                    .Scoped(new MembershipScopes())
                    .Memorizing()
                    .RacingUseCase(memorizing => new MemberRegistration(memorizing))
                    .Run(round =>
                        Enumerable.Range(0, RACERS)
                            .Select(racer => new MemberRegistration.Wish($"ada-{round}-{racer}"))
                            .ToList()
                    )
            ).Select(outcomes => outcomes.Count(outcome => outcome.Match(registered => true, _ => false, _ => false)))
                .Distinct()
        );
    }
}
