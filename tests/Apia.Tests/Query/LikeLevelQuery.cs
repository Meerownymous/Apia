using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The level that the likes of all posts reach together.</summary>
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
    /// <summary>No values, for the level is that of all posts.</summary>
    public sealed record Terms;
}
