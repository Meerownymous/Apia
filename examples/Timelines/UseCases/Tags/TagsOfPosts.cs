using Apia.Query;

namespace Timelines.UseCases.Tags;

/// <summary>Every tag on any of the posts.</summary>
public sealed class TagsOfPosts(IReadOnlyCollection<Guid> postIds) : AggregateQueryEnvelope<Tag>(
    recall => recall.Vault<Tag>().Matching(tag => postIds.Contains(tag.PostId))
);
