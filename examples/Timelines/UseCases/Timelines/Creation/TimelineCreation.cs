using Apia.Memory.Branch;

namespace Timelines.UseCases.Timelines.Creation;

/// <summary>Gives a person a new timeline; any number of timelines per person is possible.</summary>
public sealed class TimelineCreation(IBranches branches)
    : WritingUseCaseEnvelope<TimelineCreation.Wish, Timeline, Unacceptable>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var titled = !string.IsNullOrWhiteSpace(wish.Title);
        return await answer.Require(titled, () => new Unacceptable("A timeline needs a title."))
            .ThenSave(
                branch,
                new Timeline(Guid.NewGuid(), wish.OwnerId, wish.Title)
            );
    })
{
    /// <summary>A person's wish for a new timeline of the given title.</summary>
    public sealed record Wish(Guid OwnerId, string Title);
}
