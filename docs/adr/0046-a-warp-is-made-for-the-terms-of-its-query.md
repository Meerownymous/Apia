---
status: accepted
---

# A warp is made for the terms of its query

A query that a warp answers hands the values it asks with as a record named `Terms`, nested in the query, to the
`TermedAggregateQuery` or `TermedProjectionQuery` it is made of. A warp is made for those terms:
`IAggregateWarp<TTerms, T>` and `IProjectionWarp<TTerms, T>` take them in place of the query. A query that asks with no
values hands an empty `Terms`: `public sealed record Terms;`.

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
query, and nothing else decides whether a warp answers it. `IWarps` keeps its signature.

The build holds the convention:

- APIA6001 fails where a query is made of terms that are not the record named `Terms` nested in it. The terms of one
  query belong to it alone.
- APIA6003 fails where a class declares `Terms` and is made of no termed query of them, whose warps would never answer.
- APIA6002 fails where a warp is made for anything but the `Terms` of a query of its own kind and result.
- APIA1019 fails where a class of the code stands as a type argument. A warp made for a query class, such as
  `AggregateQueryEnvelope<Post>`, would answer every query that class is the base of; a type argument is an interface
  or a record.
- APIA1008 lets the empty `Terms` pass: it names the query it belongs to.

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
- Every warp states what it bypasses; no envelope sets a default. Amended by
  [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md): a warp is handed the scopes and narrows by them, and
  each warp envelope takes one lambda.
- A query made of a lambda hands no terms and answers `None` to every warp. A query that wraps another through the
  lambda of its envelope, as `RecallDecoratingAggregateQuery` does, hands no terms either. One that wears its envelope
  around another query answers as that query, its warps included.
- A warp that leaves its terms open as a type parameter (`AnyWarp<TTerms>`) fails APIA6002; only an abstract warp may
  leave them open, and the warp made of it names them. A warp for a generic query names the query's terms
  (`EntitiesWarp<T> : AggregateWarpEnvelope<EntitiesQuery<T>.Terms, T>`) and is checked.
