using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;

namespace Timelines.UseCases.CreatingTimeline;

/// <summary>Gives a person a new timeline; any number of timelines per person is possible.</summary>
public sealed class TimelineCreation(IBranches branches)
    : UseCaseEnvelope<CreateTimeline, OneOf<Timeline, Unacceptable, Stale>>(
        new AsUseCase<CreateTimeline, OneOf<Timeline, Unacceptable, Stale>>(async request =>
        {
            if (string.IsNullOrWhiteSpace(request.Title)) return new Unacceptable("A timeline needs a title.");
            var timeline = new Timeline(Guid.NewGuid(), request.OwnerId, request.Title);
            var branch = branches.Branch();
            await branch.Save(timeline);
            return await Committed(branch, timeline);
        })
    )
{
    /// <summary>The timeline once the branch is committed, or Stale.</summary>
    private static async Task<OneOf<Timeline, Unacceptable, Stale>> Committed(IBranch branch, Timeline timeline)
        => await branch.Commit().Match(OneOf<Timeline, Unacceptable, Stale> (_) => timeline, stale => stale);
}
