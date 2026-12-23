---
status: accepted
---

# A count needs no warp of its own

Amends [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md) and
[ADR-0081](0081-a-scope-says-how-far-it-narrows.md).

## Decision

Apia brings the query that counts:

```csharp
await recall.Projection(
    new CountQuery<Like>(like => like.PostId == postId)
);
```

Its terms are an `ICountTerms`, which knows its entity and hands it to whoever counts, an `IEntityCounts`. So one
`PostgresCountWarp` answers for every entity, and each `PostgresMemory` brings it.

The warp counts in SQL within the scopes. It counts through its recall where SQL would answer something else:

- An added store keeps the entity, or it has no id, as a blob.
- A condition of the query or of a scope lies outside the condition language. The store refuses it unless the blueprint
  allows it by `.AllowingUnwarpedFiltering()` ([ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md)).

Where a scope states no condition, the query answers in place of the warp. A branch loads the entities it
counts, for a statement sees no change the branch has staged.

## Why

Two count warps of the social network differed in entity and column alone. Every app would write them again.

## Consequences

- `CountQuery` and `PostgresCountWarp` suppress APIA6001 and APIA6002: their terms stand outside the query.
- A feature that changes what the store of an entity answers does not reach the count in SQL.
- On a replica, the primary creates a missing table before the count.
- `PostgresRows<T>` without a condition gives all rows. `AllPostgresRows<T>` is gone.

## Rejected

- A count warp registered for each entity: a forgotten one is silently slow.
- `Count` on `IStore`: the interface has five members already.
- A count in SQL inside a branch: it misses what the branch saved.

## Measured

| Answers a second on Postgres | One | Eight |
| --- | --- | --- |
| Likes of a post, own warp → `CountQuery` | 2 926 → 3 031 | 7 761 → 9 245 |
| The same within a scope | 2 198 → 2 284 | 5 941 → 6 830 |
| Feed of 400 posts, joined in C# → in SQL | 43 → 729 | 72 → 3 032 |

50 000 of each entity, Release, medians of six rounds.
