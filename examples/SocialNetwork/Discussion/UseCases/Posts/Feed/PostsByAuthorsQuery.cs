using Apia;
using Apia.Memory;
using Apia.Query;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Every post by any of the authors, newest first.</summary>
public sealed class PostsByAuthorsQuery(IReadOnlyCollection<Guid> authorIds) : AggregateQueryEnvelope<Post>(
    recall => Posts(recall, authorIds.ToHashSet())
)
{
    /// <summary>The posts by the authors with the given ids.</summary>
    private static IAsyncEnumerable<Post> Posts(IRecall recall, HashSet<Guid> ids) =>
        recall.Entities<Post>()
            .Matching(post => ids.Contains(post.AuthorId))
            .OrderByDescending(post => post.PostedAt)
            .ThenBy(post => post.PostId);
}
