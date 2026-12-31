---
status: accepted
---

# A count needs no warp of its own

Amends [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md) and
[ADR-0081](0081-a-scope-says-how-far-it-narrows.md).
Amended by [ADR-0089](0089-a-branch-answers-a-query-it-has-changed-itself.md): a branch counts in SQL too, unless
it has changed the entity.

## Decision

Apia includes a query that counts:

```csharp
await recall.Projection(
    new CountQuery<Like>(like => like.PostId == postId)
);
```

Its terms are an `ICountTerms`. They pass their entity to an `IEntityCounts`, which counts. So one `PostgresCountWarp`
answers for every entity, and every `PostgresMemory` includes it.

The warp counts in SQL within the scopes. It counts through its recall if SQL would give a different answer:

- An added store keeps the entity, or the entity has no id, as with a blob.
- A feature changes the entities after they are read.
- A condition of the query or of a scope is outside the condition language. The store refuses it unless the blueprint
  allows it with `.AllowingUnwarpedFiltering()`
  ([ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md)).

If a scope states no condition, the query answers in place of the warp.

## Why

The count warps of the social network only differed in entity and column. Every app would write them again.

## Consequences

- `CountQuery` and `PostgresCountWarp` suppress APIA6001_ForeignTerms and APIA6002_WarpTerms, because their terms are outside the query.
- `ImprintedEntityCounts` gives the features an empty store and reads it. If the stream comes back untouched, SQL counts
  by the conditions that they passed on.
- A feature that decorates the memory doesn't change the count.
- `PostgresRows<T>` without a condition returns all rows. `AllPostgresRows<T>` is gone.

## Rejected

- Registering a count warp for each entity: a forgotten one is slow without a warning.
- `Count` on `IStore`: the interface already has five members.

## Measured

| Answers a second on Postgres | One | Eight |
| --- | --- | --- |
| Likes of a post, own warp → `CountQuery` | 2 926 → 3 031 | 7 761 → 9 245 |
| The same within a scope | 2 198 → 2 284 | 5 941 → 6 830 |
| Feed of 400 posts, joined in C# → in SQL | 43 → 729 | 72 → 3 032 |

50 000 of each entity, Release, medians of six rounds.
