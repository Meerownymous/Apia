using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;

namespace Timelines.UseCases.CreatingTimeline;

/// <summary>Gives a person a new timeline; any number of timelines per person is possible.</summary>
public sealed class TimelineCreation(IBranches branches)
    : UseCaseEnvelope<CreateTimeline, OneOf<Timeline, Unacceptable, Stale>>(
        new AsUseCase<CreateTimeline, OneOf<Timeline, Unacceptable, Stale>>(request =>
            string.IsNullOrWhiteSpace(request.Title)
                ? Task.FromResult<OneOf<Timeline, Unacceptable, Stale>>(
                    new Unacceptable("A timeline needs a title.")
                )
                : Created(branches, new Timeline(Guid.NewGuid(), request.OwnerId, request.Title))
        )
    )
{
    private static async Task<OneOf<Timeline, Unacceptable, Stale>> Created(IBranches branches, Timeline timeline)
    {
        var branch = branches.Branch();
        await branch.Save(timeline);
        return (await branch.Commit()).Match<OneOf<Timeline, Unacceptable, Stale>>(
            _ => timeline,
            stale => stale
        );
    }
}
