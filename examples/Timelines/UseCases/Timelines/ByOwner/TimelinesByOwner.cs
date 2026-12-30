using Apia;
using Apia.Memory;

namespace Timelines.UseCases.Timelines.ByOwner;

/// <summary>All timelines of a person, sorted by title.</summary>
public sealed class TimelinesByOwner(IRecall recall) : UseCaseEnvelope<TimelinesByOwner.Wish, IReadOnlyList<Timeline>>(
    async wish =>
        ByTitle(
            await Owned(recall, wish.OwnerId)
        )
)
{
    /// <summary>Wish to see all your own timelines.</summary>
    public sealed record Wish(Guid OwnerId);

    private static async Task<IReadOnlyList<Timeline>> Owned(IRecall recall, Guid ownerId) => await
        recall.Entities<Timeline>()
            .Matching(timeline => timeline.OwnerId == ownerId)
            .ToListAsync();

    private static IReadOnlyList<Timeline> ByTitle(IReadOnlyList<Timeline> timelines) =>
        timelines.OrderBy(timeline => timeline.Title)
            .ThenBy(timeline => timeline.TimelineId)
            .ToList();
}
