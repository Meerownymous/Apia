using Apia.Query;

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>Every post in the timeline, in no particular order.</summary>
public sealed class TimelinePostsQuery(Guid timelineId) : AggregateQueryEnvelope<Post>(recall =>
        recall.Vault<Post>()
            .Matching(post => post.TimelineId == timelineId)
);
