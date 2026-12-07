using Apia.Query;
using Timelines.UseCases.Posts.Data;

namespace Timelines.UseCases.Posts.Shared;

/// <summary>Every post in the timeline, in no particular order.</summary>
public sealed class TimelinePosts(Guid timelineId) : AggregateQueryEnvelope<Post>(recall =>
        recall.Vault<Post>()
            .Matching(post => post.TimelineId == timelineId)
);
