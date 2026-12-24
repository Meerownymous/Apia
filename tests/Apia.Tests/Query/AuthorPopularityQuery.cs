using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The likes of one author's posts, held in a member that JSON leaves out.</summary>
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
    /// <summary>The author whose posts are liked.</summary>
    public sealed record Terms(Guid AuthorId);
}
