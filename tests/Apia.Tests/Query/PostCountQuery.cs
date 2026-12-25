using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for the number of posts of an author.</summary>
public sealed class PostCountQuery(Guid authorId) : ProjectionQueryEnvelope<int>(
    new TermedProjectionQuery<PostCountQuery.Terms, int>(
        new Terms(authorId),
        async (terms, recall) =>
            await recall.Entities<Post>()
                .All()
                .CountAsync(post => post.AuthorId == terms.AuthorId)
    )
)
{
    /// <summary>The author of the posts.</summary>
    public sealed record Terms(Guid AuthorId);
}
