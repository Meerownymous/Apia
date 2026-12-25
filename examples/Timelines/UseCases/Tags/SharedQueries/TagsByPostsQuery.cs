using Apia;
using Apia.Memory;
using Apia.Query;

namespace Timelines.UseCases.Tags.SharedQueries;

/// <summary>Every tag on the given posts.</summary>
public sealed class TagsByPostsQuery(IReadOnlyCollection<Guid> postIds) : AggregateQueryEnvelope<Tag>(
    recall => Tags(recall, postIds.ToHashSet())
)
{
    private static IAsyncEnumerable<Tag> Tags(IRecall recall, HashSet<Guid> ids) =>
        recall.Entities<Tag>()
            .Matching(tag => ids.Contains(tag.PostId));
}
