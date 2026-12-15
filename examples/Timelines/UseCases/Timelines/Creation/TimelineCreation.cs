using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Timelines.UseCases.Timelines.Creation;

/// <summary>Gives a person one more timeline.</summary>
public sealed class TimelineCreation(IMemorizing memorizing)
    : UseCaseEnvelope<TimelineCreation.Wish, OneOf<Timeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var timeline = new Timeline(Guid.NewGuid(), wish.OwnerId, wish.Title);
        return await answer.Require(
            !string.IsNullOrWhiteSpace(wish.Title),
            () => new Unacceptable("A timeline needs a title.")
        ).Then(async () =>
        {
            await branch.Save(timeline);
            return await branch.Commit() is { Value: Stale stale } ? stale : timeline;
        });
    })
{
    /// <summary>A person's wish for a new timeline of the given title.</summary>
    public sealed record Wish(Guid OwnerId, string Title);
}
