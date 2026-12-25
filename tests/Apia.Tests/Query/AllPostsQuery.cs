using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Every post.</summary>
public sealed class AllPostsQuery() : AggregateQueryEnvelope<Post>(
    new TermedAggregateQuery<AllPostsQuery.Terms, Post>(
        new Terms(),
        (_, recall) =>
            recall.Entities<Post>()
                .All()
    )
)
{
    /// <summary>No values.</summary>
    public sealed record Terms;
}
