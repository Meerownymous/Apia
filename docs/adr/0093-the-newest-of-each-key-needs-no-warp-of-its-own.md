---
status: accepted
---

# The newest of each key needs no warp of its own

Extends [ADR-0082](0082-a-count-needs-no-warp-of-its-own.md) to a second query.

## Decision

Apia includes a query for the newest entity of each key:

```csharp
new NewestByKeyQuery<Reading, Guid>(
    reading => reading.SensorId, sensorIds,
    reading => reading.MeasuredAt
)
```

With a start as a fourth value, it returns all entities after the start and the newest one until then. The order is
newest first. Among equal moments, the highest id is the newest.

On Postgres, `NewestByKeyWarps` answers for every entity, also in a branch. The SQL repeats the index expression of
Marten, so an index on key and moment finds the rows.

- Postgres rounds to a microsecond, so SQL returns every candidate. C# sorts them once and picks.
- If a branch has changed such an entity, the query answers
  ([ADR-0089](0089-a-branch-answers-a-query-it-has-changed-itself.md)).

The query answers if no index begins with the key, if a JSON converter writes the moment, or in the cases of ADR-0082.
It also answers if a feature adds a condition, such as one that hides entities.

## Why

An app that records each change needs the current state often, and wrote this SQL itself.

## Consequences

- The moment is a `DateTimeOffset`.
- Without the index, or after a change in the same branch, the query reads all entities of the keys. So a use case
  asks first and saves then.

## Rejected

- Adding what the branch has staged to the rows of SQL: no use case we know asks after it saves.
- SQL without an index: it sorts all rows of a key.
- A sort in SQL: 18,000 rows need 4 MB on disk, and ticks stay unsorted.

## Measured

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
