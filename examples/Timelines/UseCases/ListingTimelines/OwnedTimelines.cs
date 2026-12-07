using Apia.Memory;
using Timelines.Entities;

namespace Timelines.UseCases.ListingTimelines;

/// <summary>Lists all timelines of a person, by title.</summary>
public sealed class OwnedTimelines(IRecall recall) : UseCaseEnvelope<ListTimelines, IReadOnlyList<Timeline>>(
    new AsUseCase<ListTimelines, IReadOnlyList<Timeline>>(
        async request => ByTitle(await Owned(recall, request.OwnerId))
    )
)
{
    /// <summary>Every timeline of the person.</summary>
    private static async Task<IReadOnlyList<Timeline>> Owned(IRecall recall, Guid ownerId)
        => await recall.Vault<Timeline>().Matching(timeline => timeline.OwnerId == ownerId).ToListAsync();

    /// <summary>The timelines in the order of their titles.</summary>
    private static IReadOnlyList<Timeline> ByTitle(IReadOnlyList<Timeline> timelines)
        => timelines.OrderBy(timeline => timeline.Title).ThenBy(timeline => timeline.TimelineId).ToList();
}
