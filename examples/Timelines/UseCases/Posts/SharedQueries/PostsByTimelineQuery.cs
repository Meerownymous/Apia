using Apia;
using Apia.Query;

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>A query for every post in a timeline, in no fixed order.</summary>
public sealed class PostsByTimelineQuery(Guid timelineId) : AggregateQueryEnvelope<Post>(recall =>
        recall.Entities<Post>()
            .Matching(post => post.TimelineId == timelineId)
);
