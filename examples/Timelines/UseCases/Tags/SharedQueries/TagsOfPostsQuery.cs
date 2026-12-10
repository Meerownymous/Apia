using Apia;
using Apia.Memory;
using Apia.Query;

namespace Timelines.UseCases.Tags.SharedQueries;

/// <summary>Every tag on any of the posts.</summary>
public sealed class TagsOfPostsQuery(IReadOnlyCollection<Guid> postIds) : AggregateQueryEnvelope<Tag>(
    recall => Tags(recall, postIds.ToHashSet())
)
{
    /// <summary>The tags on the posts, each asked of the ids at a constant cost.</summary>
    private static IAsyncEnumerable<Tag> Tags(IRecall recall, HashSet<Guid> ids) =>
        recall.Matching<Tag>(tag => ids.Contains(tag.PostId));
}
