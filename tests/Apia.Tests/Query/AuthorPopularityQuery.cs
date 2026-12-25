using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for the likes of an author's posts.</summary>
// JSON leaves out the likes in its answer.
public sealed class AuthorPopularityQuery(Guid authorId) : ProjectionQueryEnvelope<AuthorPopularity>(
    new TermedProjectionQuery<AuthorPopularityQuery.Terms, AuthorPopularity>(
        new Terms(authorId),
        async (terms, recall) =>
            new AuthorPopularity(
                terms.AuthorId,
                await recall.Entities<Post>()
                    .All()
                    .Where(post => post.AuthorId == terms.AuthorId)
                    .Select(post => post.LikeCount)
                    .SumAsync()
            )
    )
)
{
    /// <summary>The author of the posts.</summary>
    public sealed record Terms(Guid AuthorId);
}
