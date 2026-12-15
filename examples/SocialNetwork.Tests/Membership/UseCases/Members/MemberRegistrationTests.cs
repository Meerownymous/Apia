using Apia;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using SocialNetwork.Membership;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.Membership.UseCases.Members.Registration;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Racing;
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
        var membership = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes());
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
        var membership = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes());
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
        var membership = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes());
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
            new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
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
            new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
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
            new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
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
            new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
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
        var membership = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes());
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
            new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
                .Memorizing()
        );
        await registration.Run(new("ada"));

        Assert.True(
            await registration.Run(new("a da"))
                .Match(member => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheUsernameIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new MemberRegistration(
                new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
                    .Memorizing()
            ).Run(new(" "))
                .Match(_ => false, unacceptable => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoMember_WhenTheUsernameIsBlank(IFreshMemories memories)
    {
        var membership = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes());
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
        var registrations = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
            .Memorizing()
            .RacingUseCase(memorizing => new MemberRegistration(memorizing));
        var memberCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            memberCounts.Add(
                (
                    await registrations.Run(
                        Enumerable.Repeat(
                            new MemberRegistration.Wish($"ada-{round}"),
                            RACERS
                        ).ToList()
                    )
                ).Count(outcome => outcome.Match(member => true, _ => false, _ => false))
            );
        }

        Assert.Equal([1], memberCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersUsernameTakenToEveryOther_WhenManyRaceForOneUsername(IFreshMemories memories)
    {
        var registrations = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
            .Memorizing()
            .RacingUseCase(memorizing => new MemberRegistration(memorizing));
        var refusalCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            refusalCounts.Add(
                (
                    await registrations.Run(
                        Enumerable.Repeat(
                            new MemberRegistration.Wish($"ada-{round}"),
                            RACERS
                        ).ToList()
                    )
                ).Count(outcome => outcome.Match(_ => false, _ => false, usernameTaken => true))
            );
        }

        Assert.Equal([RACERS - 1], refusalCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOneMember_WhenManyRaceForOneUsernameInDifferentSpellings(IFreshMemories memories)
    {
        var registrations = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
            .Memorizing()
            .RacingUseCase(memorizing => new MemberRegistration(memorizing));
        var memberCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            memberCounts.Add(
                (
                    await registrations.Run(
                        [
                            new($"ada-{round}"),
                            new($"ADA-{round}"),
                            new($" Ada-{round}"),
                            new($"aDa-{round} ")
                        ]
                    )
                ).Count(outcome => outcome.Match(member => true, _ => false, _ => false))
            );
        }

        Assert.Equal([1], memberCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheMemberItAnswers_WhenManyRaceForOneUsernameInDifferentSpellings(IFreshMemories memories)
    {
        var membership = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes());
        var registrations = membership.Memorizing()
            .RacingUseCase(memorizing => new MemberRegistration(memorizing));
        var answeredUsernames = new List<string>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            answeredUsernames.AddRange(
                (
                    await registrations.Run(
                        [
                            new($"ada-{round}"),
                            new($"ADA-{round}"),
                            new($" Ada-{round}"),
                            new($"aDa-{round} ")
                        ]
                    )
                ).SelectMany(outcome => outcome.Match<string[]>(member => [member.Username], _ => [], _ => []))
            );
        }

        Assert.Equal(
            answeredUsernames.Order(),
            await membership.Entities<Member>()
                .All()
                .Select(member => member.Username)
                .OrderBy(username => username)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersEveryMember_WhenManyRegisterDistinctUsernamesAtOnce(IFreshMemories memories)
    {
        var registrations = new ScopedMemory(memories.Memory(), new EmptyWarps(), new MembershipScopes())
            .Memorizing()
            .RacingUseCase(memorizing => new MemberRegistration(memorizing));
        var memberCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, ROUNDS))
        {
            memberCounts.Add(
                (
                    await registrations.Run(
                        Enumerable.Range(0, RACERS)
                            .Select(racer => new MemberRegistration.Wish($"ada-{round}-{racer}"))
                            .ToList()
                    )
                ).Count(outcome => outcome.Match(member => true, _ => false, _ => false))
            );
        }

        Assert.Equal([RACERS], memberCounts.Distinct());
    }
}
