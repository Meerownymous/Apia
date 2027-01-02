---
status: accepted
---

# A warp is made for the terms of its query

## Decision

A query that a warp answers is made of a `TermedAggregateQuery` or a `TermedProjectionQuery` and gives it its values.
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

The query gives its terms to a warp made for them, and answers `None` to any other. A query that asks with no values
names itself, and its warp is made for `NoTerms<AllPostsQuery>`.

## Why

A warp needs the values that the query asks with, but a query keeps them private.

A record of the values is pure data, like the `Wish` of a use case.

## Consequences

- APIA6001_ForeignTerms to APIA6003_UnhandedTerms enforce this in the build.
- A query without a warp stays a lambda and answers `None` to every warp.
- The terms of `CountQuery` and `NewestByKeyQuery` are outside the query
  ([ADR-0082](0082-a-count-needs-no-warp-of-its-own.md)).

## Rejected

- A query as a record: it has behaviour.
- An abstract warp nested in the query, which reads its private fields: each such query would contain logic for its
  warps.
- A member that returns the values: it is a getter.
- A registry from terms to queries: a forgotten registration fails at runtime.
- A warp that only reads faster through the recall: it couldn't use its own statement.
- A tuple in the query envelope: two queries with values of the same shape would get the same warp.
