using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Timelines.Data;

namespace Timelines.UseCases.Timelines.TimelineCreation;

/// <summary>Gives a person a new timeline; any number of timelines per person is possible.</summary>
public sealed class TimelineCreation(IBranches branches)
    : UseCaseEnvelope<TimelineCreation.Wish, OneOf<Timeline, Unacceptable, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var timeline = new Timeline(Guid.NewGuid(), wish.OwnerId, wish.Title);
        return string.IsNullOrWhiteSpace(wish.Title)
            ? new Unacceptable("A timeline needs a title.")
            : await branch
                .Save(timeline)
                .Then(branch.Commit) is { Value: Stale stale }
                    ? stale
                    : timeline;
    })
{
    /// <summary>A person's wish for a new timeline of the given title.</summary>
    public sealed record Wish(Guid OwnerId, string Title);
}
