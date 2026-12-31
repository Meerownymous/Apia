---
status: accepted
---

# A query without values names itself

## Decision

If a warp answers a query and the query asks with no values, we build the query from an `UntermedAggregateQuery` or an
`UntermedProjectionQuery`. The query names itself there, and its warp is made for the `NoTerms` of that name.

```csharp
public sealed class AllPostsQuery() : AggregateQueryEnvelope<Post>(
    new UntermedAggregateQuery<AllPostsQuery, Post>(recall =>
        recall.Entities<Post>()
            .All()
    )
);

public sealed class ReversedAllPostsWarp()
    : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(…);
```

This amends [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md) and
[ADR-0047](0047-a-type-argument-is-an-interface-or-a-record.md).

## Why

Each such query declared its own empty `Terms`. SNIP1008_EmptyObject reports an empty class, so every app needed an
exception for it. Now Apia has one empty record for all of them.

## Consequences

- APIA6001_ForeignTerms reports a query that names another one, because the warp of the other query would answer it.
- APIA6002_WarpTerms reports `NoTerms` of a query that has `Terms`.
- SNIP1019_ClassArgument allows a class that only serves as a name.

## Rejected

- One `NoTerms` for all queries: a warp of posts would answer every query of posts.
- A text as the name: the compiler doesn't check a text.
