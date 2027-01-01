using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Replycate;

namespace Timelines.UseCases.Timelines.Creation;

/// <summary>Creates a timeline for a person.</summary>
public sealed class TimelineCreation(IMemorizing memorizing)
    : UseCaseEnvelope<TimelineCreation.Wish, OneOf<TimelineCreation.Created, Unacceptable, Conflict>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var timeline = new Timeline(Guid.NewGuid(), wish.OwnerId, wish.Title);
        return await answer.Require(
            !string.IsNullOrWhiteSpace(wish.Title),
            () => new Unacceptable("A timeline needs a title.")
        ).Then(async () =>
        {
            await branch.Save(timeline);
            return await branch.Commit() is { Value: Stale }
                ? new Conflict("Another change came first, so the timeline was not created. Try again.")
                : new Created(timeline.TimelineId);
        });
    })
{
    /// <summary>Wish for a new timeline.</summary>
    public sealed record Wish(Guid OwnerId, string Title);

    /// <summary>Outcome: the person has the new timeline.</summary>
    public readonly record struct Created(Guid TimelineId);
}
