using Apia.Memory;
using Apia.Query;
using Timelines.Entities;

namespace Timelines.UseCases;

/// <summary>Every post in the timeline, in no particular order.</summary>
public sealed record TimelinePosts(Guid TimelineId) : IAggregateQuery<Post>
{
    public IAsyncEnumerable<Post> Results(IRecall recall)
        => recall.Vault<Post>().Matching(post => post.TimelineId == TimelineId);
}
