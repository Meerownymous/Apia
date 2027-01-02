using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using Replycate;
using Timelines.UseCases.Timelines;

namespace Timelines.Eluvion.UseCases.Timelines.Creation;

/// <summary>Creates a timeline for a person.</summary>
public sealed class TimelineCreation(IMemorizing memorizing)
    : UseCaseEnvelope<TimelineCreation.Wish, OneOf<TimelineCreation.Created, Unacceptable, Conflict>>(seed =>
    {
        var branch = memorizing.NewBranch();
        return seed
            .VerifiedAgainst(new UntitledTimeline())
            .Craft(new WishAsTimeline())
            .Effect(new InBranch<Timeline>(branch))
            .Craft(new TimelineAsCreated())
            .CraftOrElse(
                new CommittedBranch<TimelineCreation.Created>(branch, new Conflict("Another change came first, so the timeline was not created. Try again.")),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish for a new timeline.</summary>
    public sealed record Wish(Guid OwnerId, string Title);

    /// <summary>Outcome: the person has the new timeline.</summary>
    public sealed record Created(Guid TimelineId);
}
