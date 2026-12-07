using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Timelines.UseCases.Timelines.Creation;

/// <summary>Gives a person a new timeline; any number of timelines per person is possible.</summary>
public sealed class TimelineCreation(IBranches branches)
    : UseCaseEnvelope<TimelineCreation.Wish, OneOf<Timeline, Unacceptable, Stale>>(
        stale => stale,
        async (wish, answer) =>
        {
            var branch = branches.Branch();
            var untitled = string.IsNullOrWhiteSpace(wish.Title);
            var timeline = new Timeline(Guid.NewGuid(), wish.OwnerId, wish.Title);
            await branch.Save(timeline);
            return await answer.When(untitled, () => new Unacceptable("A timeline needs a title."))
                .ElseCommit(branch, timeline);
        }
    )
{
    /// <summary>A person's wish for a new timeline of the given title.</summary>
    public sealed record Wish(Guid OwnerId, string Title);
}
