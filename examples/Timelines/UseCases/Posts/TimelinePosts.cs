using Apia.Query;

namespace Timelines.UseCases.Posts;

/// <summary>Every post in the timeline, in no particular order.</summary>
public sealed class TimelinePosts(Guid timelineId) : AggregateQueryEnvelope<Post>(
    recall => recall.Vault<Post>().Matching(post => post.TimelineId == timelineId)
);
