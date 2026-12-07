using Apia.Query;

namespace Timelines.UseCases.Tags.SharedQueries;

/// <summary>Every tag on any of the posts.</summary>
public sealed class TagsOfPostsQuery(IReadOnlyCollection<Guid> postIds) : AggregateQueryEnvelope<Tag>(
    recall =>
        recall.Vault<Tag>()
            .Matching(tag => postIds.Contains(tag.PostId))
);
