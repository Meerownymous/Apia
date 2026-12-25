using Apia;
using Apia.Memory;
using Apia.Query;

namespace Timelines.UseCases.Tags.SharedQueries;

/// <summary>A query for every tag on one of the given posts.</summary>
public sealed class TagsByPostsQuery(IReadOnlyCollection<Guid> postIds) : AggregateQueryEnvelope<Tag>(
    recall => Tags(recall, postIds.ToHashSet())
)
{
    /// <summary>The tags on the posts with the given ids.</summary>
    private static IAsyncEnumerable<Tag> Tags(IRecall recall, HashSet<Guid> ids) =>
        recall.Entities<Tag>()
            .Matching(tag => ids.Contains(tag.PostId));
}
