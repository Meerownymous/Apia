using Apia;
using Apia.Memory;

namespace Timelines.UseCases.Timelines.ByOwner;

/// <summary>Lists all timelines of a person, by title.</summary>
public sealed class TimelinesByOwner(IRecall recall) : UseCaseEnvelope<TimelinesByOwner.Wish, IReadOnlyList<Timeline>>(
    async wish =>
        ByTitle(
            await Owned(recall, wish.OwnerId)
        )
)
{
    /// <summary>A person's wish to see all their timelines.</summary>
    public sealed record Wish(Guid OwnerId);

    /// <summary>Every timeline of the person.</summary>
    private static async Task<IReadOnlyList<Timeline>> Owned(IRecall recall, Guid ownerId) => await
        recall.Entities<Timeline>()
            .Matching(timeline => timeline.OwnerId == ownerId)
            .ToListAsync();

    /// <summary>The timelines in the order of their titles.</summary>
    private static IReadOnlyList<Timeline> ByTitle(IReadOnlyList<Timeline> timelines) =>
        timelines.OrderBy(timeline => timeline.Title)
            .ThenBy(timeline => timeline.TimelineId)
            .ToList();
}
