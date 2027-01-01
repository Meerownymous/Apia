# APIA6002_WarpTerms: A warp is made for the terms of its query

| Tolerant | Harsh |
| --- | --- |
| warning | error |

A warp finds its query by the type of the terms. If the type belongs to no fitting query, the warp never answers, and the
query stays slow without an error.

```csharp
// Breaks the rule: the warp names the query.
public sealed class FeedWarp(IDocumentStore store)
    : AggregateWarpEnvelope<FeedQuery, Post>(…);

// Follows it: the warp names the terms of the query.
public sealed class FeedWarp(IDocumentStore store)
    : AggregateWarpEnvelope<FeedQuery.Terms, Post>(…);
```

The warp of a query without values is made for `NoTerms<AllPostsQuery>`.

## What it reports

- A warp for a type that is no record named `Terms`, nested in a query
- A warp with another result than its query, or of the other kind: a projection for an aggregate
- `NoTerms` of a query that has `Terms`
- A warp that leaves its terms open as a type parameter

## What passes

- An abstract warp that leaves its terms open
