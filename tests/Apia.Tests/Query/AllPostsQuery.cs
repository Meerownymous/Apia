using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Every post there is.</summary>
public sealed class AllPostsQuery() : AggregateQueryEnvelope<Post>(
    new TermedAggregateQuery<AllPostsQuery.Terms, Post>(
        new Terms(),
        (_, recall) =>
            recall.Entities<Post>()
                .All()
    )
)
{
    /// <summary>No value: the query asks for every post.</summary>
    public sealed record Terms;
}
