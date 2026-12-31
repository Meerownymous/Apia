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

- SQL leaves out what the branch has staged, and the warp adds it in C#. `Entities<Changed>()` of a recall lists it.
- Postgres rounds to a microsecond, so SQL returns every candidate and C# picks.

The query answers if no index begins with the key, or in the cases of ADR-0082.

## Why

An app that records each change needs the current state often, and had to write this SQL itself.

## Consequences

- The moment is a `DateTimeOffset`.
- Without the index, the query reads all entities of the keys.

## Rejected

- Loading the entities inside a branch, as a count does: an app asks this before each write.
- SQL without an index: it sorts all rows of a key.

## Measured

| 360 keys, median ms | 18,000 | 180,000 |
| --- | --- | --- |
| Newest: query without a warp | 370 | 1,044 |
| Newest: warp of the app | 19 | 15 |
| Newest: `NewestByKeyQuery` | 17 | 14 |
| Newest: in a branch, ten staged | 18 | 19 |
| Since a start: warp of the app | 45 | 19 |
| Since a start: `NewestByKeyQuery` | 72 | 26 |

Release, with other work on the machine.
