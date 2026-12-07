using Apia.Query;
using Timelines.Entities;

namespace Timelines.Query;

/// <summary>Every post in the timeline, in no particular order.</summary>
public sealed class TimelinePosts(Guid timelineId) : AggregateQueryEnvelope<Post>(
    new AsAggregateQuery<Post>(recall => recall.Vault<Post>().Matching(post => post.TimelineId == timelineId))
)
{
    public Guid TimelineId { get; } = timelineId;
}
