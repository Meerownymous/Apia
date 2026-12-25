using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for the level that the likes of all posts reach together.</summary>
public sealed class LikeLevelQuery() : ProjectionQueryEnvelope<LikeLevel>(
    new TermedProjectionQuery<LikeLevelQuery.Terms, LikeLevel>(
        new Terms(),
        async (_, recall) =>
            new LikeLevel(
                await recall.Entities<Post>()
                    .All()
                    .Select(post => post.LikeCount)
                    .SumAsync()
            )
    )
)
{
    /// <summary>No values, for the query always reads all posts.</summary>
    public sealed record Terms;
}
