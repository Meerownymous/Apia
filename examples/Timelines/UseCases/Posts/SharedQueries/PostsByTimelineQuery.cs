using Apia;
using Apia.Query;

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>Every post in the timeline, in no particular order.</summary>
public sealed class PostsByTimelineQuery(Guid timelineId) : AggregateQueryEnvelope<Post>(recall =>
        recall.Entities<Post>()
            .Matching(post => post.TimelineId == timelineId)
);
