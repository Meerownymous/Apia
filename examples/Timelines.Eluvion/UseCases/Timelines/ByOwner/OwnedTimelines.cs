using Apia;
using Apia.Memory;
using Eluvion.Craft;
using Timelines.UseCases.Timelines;

namespace Timelines.Eluvion.UseCases.Timelines.ByOwner;

/// <summary>Timelines of the person in the wish.</summary>
public sealed class OwnedTimelines(IRecall recall) : CraftEnvelope<TimelinesByOwner.Wish, IReadOnlyList<Timeline>>(async (wish, cancel) =>
    await recall.Entities<Timeline>()
        .Matching(timeline => timeline.OwnerId == wish.OwnerId)
        .ToListAsync(cancel)
);
