using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;

namespace Timelines.UseCases.TimelineCreation;

/// <summary>Gives a person a new timeline; any number of timelines per person is possible.</summary>
public sealed class TimelineCreation(IBranches branches)
    : UseCaseEnvelope<CreateTimeline, OneOf<Timeline, Unacceptable, Stale>>(async request =>
    {
        var branch = branches.Branch();
        var timeline = new Timeline(Guid.NewGuid(), request.OwnerId, request.Title);
        return string.IsNullOrWhiteSpace(request.Title)
            ? new Unacceptable("A timeline needs a title.")
            : await branch
                .Save(timeline)
                .Then(branch.Commit) is { Value: Stale stale }
                    ? stale
                    : timeline;
    });
