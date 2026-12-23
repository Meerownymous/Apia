---
status: accepted
---

# A memory brings the contents of its blobs

Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md) and [ADR-0033](0033-a-memory-is-composed-of-blueprints.md).

## Decision

A `BlobFeature` without contents keeps raw data where its memory does:

```csharp
new FileMemory(
    "data",
    new EntityBlueprint<Poster>(
        poster => poster.PosterId,
        new BlobFeature()
    )
)
```

| Memory | Its contents |
| --- | --- |
| `RamMemory` | `RamContents` |
| `FileMemory` | `FileContents` in `contents` under its directory |
| `PostgresMemory` | `PostgresContents` in its schema, through its Marten store |

`Imprinted` of `IFeature` and `IBlueprint` takes these contents beside the memory. `new BlobFeature(contents)` keeps raw
data elsewhere.

## Why

We do not want a blueprint to change with the backend. We do not want raw data in the process beside a durable memory
by mistake, for it is lost with the process.

## Consequences

- An `IFeature` or `IBlueprint` of an application takes the new signature.
- On Postgres, a large blob holds a connection of the memory's pool while it streams or uploads. As many at once as the
  pool is wide hold up every read and commit.
- Copying a large stored blob takes two connections. As many copies at once as the pool is wide wait for each other
  until the timeout.
- `new PostgresContents(connection, schema, poolSize)` gives raw data a pool of its own ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
- With a replica, raw data is written and read on the primary.

## Rejected

- `RamContents` as the default of the feature: a durable memory would lose its raw data.
- Contents as a parameter of the memory: a feature has them already.
