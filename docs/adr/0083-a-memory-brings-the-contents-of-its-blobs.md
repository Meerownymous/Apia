---
status: accepted
---

# A memory brings the contents of its blobs

Amended by [ADR-0092](0092-raw-data-lies-in-s3-or-azure.md): packages for S3 and Azure.
Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md) and [ADR-0033](0033-a-memory-is-composed-of-blueprints.md).

## Decision

A `BlobFeature` without contents keeps raw data in the same place as its memory:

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

`Imprinted` of `IFeature` and `IBlueprint` takes these contents in addition to the memory. `new BlobFeature(contents)`
keeps raw data elsewhere.

## Why

A blueprint should stay the same when you change the backend. And if a durable memory kept its raw data in the process
by mistake, that data would be lost when the process ends.

## Consequences

- If an application has its own `IFeature` or `IBlueprint`, it needs the new signature.
- On Postgres, a large blob uses a connection of the memory's pool while it streams or uploads. If such blobs use the
  whole pool, every read and commit has to wait.
- Copying a large stored blob takes two connections. If as many copies run at once as the pool has connections, they
  wait for each other until the timeout.
- `new PostgresContents(connection, schema, poolSize)` gives raw data its own pool
  ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
- With a replica, raw data is written and read on the primary.

## Rejected

- `RamContents` as the default of the feature: a durable memory would lose its raw data.
- Contents as a parameter of the memory: a feature already has them.
