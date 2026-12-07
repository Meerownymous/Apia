using Apia.Memory;
using Timelines.Entities;

namespace Timelines.UseCases.ListingTimelines;

/// <summary>Lists all timelines of a person, by title.</summary>
public sealed class OwnedTimelines(IRecall recall) : IUseCase<ListTimelines, IReadOnlyList<Timeline>>
{
    public async Task<IReadOnlyList<Timeline>> Run(ListTimelines request)
        => (await recall.Vault<Timeline>().Matching(timeline => timeline.OwnerId == request.OwnerId).ToListAsync())
            .OrderBy(timeline => timeline.Title)
            .ThenBy(timeline => timeline.TimelineId)
            .ToList();
}
