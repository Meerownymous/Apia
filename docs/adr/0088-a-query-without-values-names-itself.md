---
status: accepted
---

# A query without values names itself

## Decision

A query that a warp answers and that asks with no values is made of an `UntermedAggregateQuery` or an
`UntermedProjectionQuery`. It names itself there, and its warp is made for the `NoTerms` of that name.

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

Each such query declared an empty `Terms` of its own. SNIP1008_EmptyObject reports an empty class, so every app needed
an exception to it. Now one empty record stands in Apia.

## Consequences

- APIA6001 reports a query that names another one, for a warp of the other would answer it.
- APIA6002 reports `NoTerms` of a query that has `Terms`.
- SNIP1019_ClassArgument passes a class that serves as a name alone.

## Rejected

- One `NoTerms` for all queries: a warp of posts would answer every query of posts.
- A text as the name: the compiler checks no text.
