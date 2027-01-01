# APIA6001_ForeignTerms: A query passes its own terms

| Tolerant | Harsh |
| --- | --- |
| warning | error |

A warp finds its query by the type of the terms. If two queries share one type, the warp of one answers the other too.

```csharp
// Breaks the rule: other queries can use these terms too.
public sealed record Terms(int Limit);

public sealed class FeedQuery(int limit)
    : AggregateQueryEnvelope<Post>(
        new TermedAggregateQuery<Terms, Post>(new Terms(limit), Feed)
    );

// Follows it: the terms are nested in their query.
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

A query without values names itself: `new UntermedAggregateQuery<AllPostsQuery, Post>(recall => …)`.

## What it reports

- Terms from outside the query, or from another query
- Nested terms that are no record, or have another name than `Terms`

## What passes

- A type parameter of the query
