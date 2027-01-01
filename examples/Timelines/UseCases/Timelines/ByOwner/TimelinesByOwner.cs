using Apia;
using Apia.Memory;

namespace Timelines.UseCases.Timelines.ByOwner;

/// <summary>All timelines of a person, sorted by title.</summary>
public sealed class TimelinesByOwner(IRecall recall) : UseCaseEnvelope<TimelinesByOwner.Wish, IReadOnlyList<TimelinesByOwner.TitledTimeline>>(
    async wish =>
        ByTitle(
            await Owned(recall, wish.OwnerId)
        )
)
{
    /// <summary>Wish to see all your own timelines.</summary>
    public sealed record Wish(Guid OwnerId);

    /// <summary>Title of a timeline, with its id.</summary>
    public sealed record TitledTimeline(Guid TimelineId, string Title);

    private static async Task<IReadOnlyList<Timeline>> Owned(IRecall recall, Guid ownerId) => await
        recall.Entities<Timeline>()
            .Matching(timeline => timeline.OwnerId == ownerId)
            .ToListAsync();

    private static IReadOnlyList<TitledTimeline> ByTitle(IReadOnlyList<Timeline> timelines) =>
        timelines.OrderBy(timeline => timeline.Title)
            .ThenBy(timeline => timeline.TimelineId)
            .Select(timeline => new TitledTimeline(timeline.TimelineId, timeline.Title))
            .ToList();
}
