using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for every post.</summary>
public sealed class AllPostsQuery() : AggregateQueryEnvelope<Post>(
    new TermedAggregateQuery<AllPostsQuery.Terms, Post>(
        new Terms(),
        (_, recall) =>
            recall.Entities<Post>()
                .All()
    )
)
{
    /// <summary>No values, for the query always reads every post.</summary>
    public sealed record Terms;
}
