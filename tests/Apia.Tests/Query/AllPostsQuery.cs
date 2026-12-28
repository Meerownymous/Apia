using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Every post.</summary>
public sealed class AllPostsQuery() : AggregateQueryEnvelope<Post>(
    new UntermedAggregateQuery<AllPostsQuery, Post>(recall =>
        recall.Entities<Post>()
            .All()
    )
);
