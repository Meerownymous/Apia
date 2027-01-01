using Apia;
using Apia.Memory.Branch;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Eluvion.Refusal;
using Eluvion.UseCase;
using SocialNetwork.Eluvion.Membership.UseCases.Members.Registration;
using SocialNetwork.Membership;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.Tests.Memory;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.Membership.UseCases.Members;

public sealed class MemberRegistrationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_MakesThePersonAMember_WithoutTheBlanksAround(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        var outcome = await new MemberRegistration(membership.Memorizing())
            .Yield(new(" Ada Lovelace "));

        Assert.Equal(
            [(outcome.Match(registered => registered.MemberId, _ => Guid.Empty, _ => Guid.Empty), "Ada Lovelace")],
            await membership.Entities<Member>()
                .All()
                .Select(member => (member.MemberId, member.Username))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenAMemberHoldsTheUsername(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Memory()
                .Memorizing()
        );
        await registration.Yield(new("ada"));

        Assert.Equal<object>(
            new Conflict("This username is taken."),
            (
                await registration.Yield(new("ada"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenAMemberHoldsItInOtherCapitalsOfAnotherAlphabet(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Memory()
                .Memorizing()
        );
        await registration.Yield(new("νίκος"));

        Assert.Equal<object>(
            new Conflict("This username is taken."),
            (
                await registration.Yield(new("ΝΊΚΟΣ"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenAMemberHoldsItWithoutTheBlanksAround(IFreshMemories memories)
    {
        var registration = new MemberRegistration(
            memories.Memory()
                .Memorizing()
        );
        await registration.Yield(new("ada"));

        Assert.Equal<object>(
            new Conflict("This username is taken."),
            (
                await registration.Yield(new(" ada\t"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsTheMemberAsTheyAre_WhenAnotherAsksForTheirUsername(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        var registration = new MemberRegistration(membership.Memorizing());
        await registration.Yield(new("ada"));
        await registration.Yield(new("ADA"));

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
    public async Task Yield_TellsUsernamesApartByTheBlanksWithin(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());
        var registration = new MemberRegistration(membership.Memorizing());
        await registration.Yield(new("ada"));
        await registration.Yield(new("a da"));

        Assert.Equal(
            2,
            await membership.Recall()
                .Projection(new CountQuery<Member>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsUnacceptable_WhenTheUsernameIsBlank(IFreshMemories memories)
    {
        Assert.Equal<object>(
            new Unacceptable("A member needs a username."),
            (
                await new MemberRegistration(
                    memories.Memory()
                        .Memorizing()
                ).Yield(new(" "))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_LeavesNoMember_WhenTheUsernameIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new MemberRegistration(memory.Memorizing())
            .Yield(new(" "));

        Assert.Empty(
            await memory.Entities<Member>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenTheSameUsernameComesFirst(IFreshMemories memories)
    {
        var membership = memories.Memory()
            .Scoped(new MembershipScopes());

        Assert.Equal<object>(
            new Conflict("This username is taken."),
            (
                await new MemberRegistration(
                    new CommitDelayingMemorizing(
                        membership.Memorizing(),
                        () =>
                            new MemberRegistration(membership.Memorizing())
                                .Yield(new("ADA"))
                    )
                ).Yield(new("ada"))
            ).Value
        );
    }
}
