using Apia.Query;
using Timelines.Entities;

namespace Timelines.Query;

/// <summary>Every tag on any of the posts.</summary>
public sealed class TagsOfPosts(IReadOnlyCollection<Guid> postIds) : AggregateQueryEnvelope<Tag>(
    new AsAggregateQuery<Tag>(recall => recall.Vault<Tag>().Matching(tag => postIds.Contains(tag.PostId)))
)
{
    public IReadOnlyCollection<Guid> PostIds { get; } = postIds;
}
