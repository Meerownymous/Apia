using Apia.Query;
using Timelines.UseCases.Tags.Data;

namespace Timelines.UseCases.Tags.Shared;

/// <summary>Every tag on any of the posts.</summary>
public sealed class TagsOfPosts(IReadOnlyCollection<Guid> postIds) : AggregateQueryEnvelope<Tag>(
    recall =>
        recall.Vault<Tag>()
            .Matching(tag => postIds.Contains(tag.PostId))
);
