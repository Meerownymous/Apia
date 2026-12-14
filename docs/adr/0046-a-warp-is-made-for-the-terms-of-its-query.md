---
status: accepted
---

# A warp is made for the terms of its query

A query that a warp answers hands the values it asks with as a record named `Terms`, nested in the query, to the
`TermedAggregateQuery` or `TermedProjectionQuery` it is made of. A warp is made for those terms:
`IAggregateWarp<TTerms, T>` and `IProjectionWarp<TTerms, T>` take them in place of the query. A warp of a query that
asks with no values is made for the query itself.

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

public sealed class PostgresUserFeedWarp(IDocumentStore store) : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(
    (terms, recall, condition) => ...,
    scopes => scopes.Covers<User>() || scopes.Covers<Post>() || scopes.Covers<Comment>()
);
```

The query decides whether a warp fits: `IAggregateQuery<T>.Results(warp, recall, condition)` hands the terms to a warp
made for them and answers `None` to any other, and `Bypasses(warp, scopes)` likewise. `WarpsWithAggregate` asks the
query, or hands the query itself to a warp made for it. `IWarps` keeps its signature.

The build holds the convention: APIA6001 fails where a query is made of terms that are not a record named `Terms`
nested in it, so the terms of one query belong to it alone. APIA6002 fails where a warp is made for terms whose query
answers another result, for a query that hands terms, or for anything else.

## Why

A warp needs the values the query asks with, and a query keeps them private. Every query a warp answered nested an
abstract `WarpEnvelope` that read the query's private fields and handed them to a function of five parameters. That
was a second envelope of each warp interface beside `AggregateWarpEnvelope`, it was nested, and it held logic: it
unpacked the query and set a default for `Bypasses`. An envelope is abstract, holds no logic, stands in a file of its
own and exists once per interface.

C# has no type for the constructor parameters of a class, so the values need a type of their own to reach a warp. A
record of them is pure data, and its values are its public members; the use case's `Wish` takes the same shape.

## Considered

- **A query as a record.** It holds behaviour, which a record does not.
- **A member that hands the values out.** It is a getter.
- **A registry from terms to the query's implementation.** ADR-0002 rejected registries: a forgotten registration fails
  at runtime.
- **A warp that only reads faster through the recall.** It needs no values, and it gives up the statement of its own
  that a warp exists for.
- **A tuple in the query envelope.** Two queries asking with values of the same shape would meet the same warp.

## Consequences

- Only a query that a warp answers declares terms. A query without a warp stays a lambda.
- The tie of a warp to its query's result moves from a generic constraint to APIA6002.
- Every warp states what it bypasses; no envelope sets a default.
- A query made of a lambda hands no terms and answers `None` to every warp. A query that wraps another, as
  `RecallDecoratingAggregateQuery` does, hands no terms either, as it never met a warp of its inner query before.
