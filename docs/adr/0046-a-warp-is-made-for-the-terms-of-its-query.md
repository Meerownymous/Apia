---
status: accepted
---

# A warp is made for the terms of its query

Amended by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md): a warp narrows by the scopes it is handed,
and its envelope takes one lambda.
Amended by [ADR-0082](0082-a-count-needs-no-warp-of-its-own.md): the terms of `CountQuery` stand outside it.
Amended by [ADR-0087](0087-a-query-without-values-names-itself.md): a query that asks with no values has no `Terms`.

## Decision

A query that a warp answers gives its values to the `TermedAggregateQuery` or `TermedProjectionQuery` it is made of.
The values are a record named `Terms`, nested in the query. A warp is made for those terms: `IAggregateWarp<TTerms, T>`
and `IProjectionWarp<TTerms, T>`.

```csharp
public sealed class UserFeedQuery(Guid userId, int limit) : AggregateQueryEnvelope<UserPostSummary>(
    new TermedAggregateQuery<UserFeedQuery.Terms, UserPostSummary>(
        new Terms(userId, limit),
        Feed
    )
)
{
    /// <summary>The user whose posts the feed holds, and how many it holds at most.</summary>
    public sealed record Terms(Guid UserId, int Limit);

    private static async IAsyncEnumerable<UserPostSummary> Feed(Terms terms, IRecall recall) => ...;
}

public sealed class PostgresUserFeedWarp(IDocumentStore store)
    : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(...);
```

The query gives its terms to a warp made for them and answers `None` to any other. A query that asks with no values
has an empty `Terms`.

## Why

A warp needs the values the query asks with, and a query keeps them private. Each such query nested an abstract
`WarpEnvelope` that read its private fields and held logic.

A record of the values is pure data, as a use case's `Wish` is.

## Consequences

- APIA6001 to APIA6003 hold the build to it.
- A query without a warp stays a lambda and answers `None` to every warp.

## Rejected

- A query as a record: it holds behaviour.
- A member that hands the values out: it is a getter.
- A registry from terms to queries: a forgotten registration fails at runtime.
- A warp that only reads faster through the recall: it gives up its own statement.
- A tuple in the query envelope: two queries with values of one shape meet the same warp.
