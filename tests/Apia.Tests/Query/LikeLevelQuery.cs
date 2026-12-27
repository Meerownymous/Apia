using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Foreign;

namespace Apia.Tests.Query;

/// <summary>Level that the likes of all posts reach together.</summary>
public sealed class LikeLevelQuery() : ProjectionQueryEnvelope<LikeLevel>(
    new UntermedProjectionQuery<LikeLevelQuery, LikeLevel>(async recall =>
        new LikeLevel(
            await recall.Entities<Post>()
                .All()
                .Select(post => post.LikeCount)
                .SumAsync()
        )
    )
);
