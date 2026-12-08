using Apia;
using Apia.Memory;

namespace Timelines.UseCases.Timelines;

/// <summary>The timelines of one person, as the recall holds them.</summary>
public sealed class TimelineOwnership(IRecall recall, Guid ownerId) : IOwnership
{
    public async Task<bool> Includes(Guid id) => await
        recall.Entity<Timeline>(id)
            .Match(timeline => timeline.OwnerId == ownerId, _ => false);
}
