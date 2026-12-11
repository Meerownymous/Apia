using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Timelines.UseCases.Timelines.Creation;

/// <summary>Gives a person a new timeline; any number of timelines per person is possible.</summary>
public sealed class TimelineCreation(IBranches branches)
    : UseCaseEnvelope<TimelineCreation.Wish, OneOf<Timeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var timeline = new Timeline(Guid.NewGuid(), wish.OwnerId, wish.Title);
        return await answer.Require(
            !string.IsNullOrWhiteSpace(wish.Title),
            () => new Unacceptable("A timeline needs a title.")
        )
            .Then(async () =>
            {
                await branch.Save(timeline);
                return await branch.Commit() is { Value: Stale stale } ? stale : timeline;
            });
    })
{
    /// <summary>A person's wish for a new timeline of the given title.</summary>
    public sealed record Wish(Guid OwnerId, string Title);
}
