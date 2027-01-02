---
status: accepted
---

# A count needs no warp of its own

## Decision

Apia includes two queries whose warp answers for every entity. Every `PostgresMemory` includes both warps.

```csharp
new CountQuery<Like>(like => like.PostId == postId)

// The newest entity of each key.
new NewestByKeyQuery<Reading, Guid>(
    reading => reading.SensorId, sensorIds,
    reading => reading.MeasuredAt
)
```

`PostgresCountWarp` counts in SQL within the scopes. It counts through its recall if SQL would give a different answer:

- An added store keeps the entity, or the entity has no id, as with a blob.
- A feature changes the entities after they are read.
- A condition of the query or of a scope is outside the condition language
  ([ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md)).

`NewestByKeyWarps` finds the rows through an index on key and moment. Without one, the query answers itself. It also
does in the cases above, and if the branch has changed the entity
([ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md)).

With a start as a fourth value, it also returns all entities after the start. Postgres rounds to a microsecond, so SQL
returns every candidate, and C# picks.

## Why

Such warps only differ in entity and column. Every app would write them again.

## Consequences

- The terms of both are outside the query, so both suppress APIA6001_ForeignTerms and APIA6002_WarpTerms.
- Among equal moments, the highest id is the newest.
- Without the index, or after a change in the same branch, the newest are found among all entities of the keys.

## Rejected

- Registering a count warp for each entity: a forgotten one is slow without a warning.
- `Count` on `IStore`: the interface already has five members.
- The newest without an index, in SQL: it sorts all rows of a key.

## Measured

| Answers a second on Postgres | One | Eight |
| --- | --- | --- |
| Likes of a post, own warp → `CountQuery` | 2 926 → 3 031 | 7 761 → 9 245 |
| The same within a scope | 2 198 → 2 284 | 5 941 → 6 830 |
| Feed of 400 posts, joined in C# → in SQL | 43 → 729 | 72 → 3 032 |

50 000 of each entity, Release, medians of six rounds.

### The newest of each key

| 360 keys, median ms | 18,000 | 180,000 |
| --- | --- | --- |
| Newest: query without a warp | 116 | 821 |
| Newest: warp of the app | 11 | 11 |
| Newest: `NewestByKeyQuery` | 10 | 12 |
| Newest: in a branch that has saved one | 68 | 603 |
| Since a start: query without a warp | 102 | 848 |
| Since a start: warp of the app | 22 | 22 |
| Since a start: `NewestByKeyQuery` | 26 | 28 |

Release, 40 rounds, each in random order, with other work on the machine. The row with the saved entity comes from a
later run with less other work. There, a branch that had saved nothing took 9 and 9.
