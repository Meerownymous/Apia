using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Number of posts of an author.</summary>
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
    /// <summary>Author of the posts.</summary>
    public sealed record Terms(Guid AuthorId);
}
