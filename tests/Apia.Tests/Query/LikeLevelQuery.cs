using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The level that the likes of all posts reach together.</summary>
public sealed class LikeLevelQuery() : ProjectionQueryEnvelope<LikeLevel>(
    async recall =>
        new LikeLevel(
            await recall.Entities<Post>()
                .All()
                .Select(post => post.LikeCount)
                .SumAsync()
        )
);
