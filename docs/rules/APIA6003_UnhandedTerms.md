# APIA6003_UnhandedTerms: A query passes the terms it declares

| Tolerant | Harsh |
| --- | --- |
| warning | error |

A query that declares `Terms` is meant to have a warp. If it doesn't pass the terms on, its warp never answers, and the
query stays slow without an error.

```csharp
// Breaks the rule: nothing uses the terms.
public sealed class FeedQuery(int limit)
    : AggregateQueryEnvelope<Post>(recall => Feed(limit, recall))
{
    public sealed record Terms(int Limit);
}

// Follows it: the query passes them on.
public sealed class FeedQuery(int limit)
    : AggregateQueryEnvelope<Post>(
        new TermedAggregateQuery<FeedQuery.Terms, Post>(
            new Terms(limit),
            Feed
        )
    )
{
    public sealed record Terms(int Limit);
}
```

## What it reports

- A class with a nested record `Terms` that creates no termed query of it

## What passes

- A query without `Terms`
