---
status: accepted
---

# A memory is composed of blueprints

## Decision

A memory takes one `EntityBlueprint<T>` for each entity. The blueprint names the entity's id and its features, and stays
the same on every backend.

```csharp
new FileMemory(
    "shop",
    new EntityBlueprint<Post>(post => post.PostId),
    new EntityBlueprint<Poster>(poster => poster.PosterId)
        .WithBlobs()
);
```

An `IFeature` gives an entity something beyond being stored. It gets the store of that one entity and returns it
decorated (`Imprinted`).

A memory brings the contents for the raw data of its blobs. `new BlobFeature(contents)` keeps raw data elsewhere.

| Memory | Its contents |
| --- | --- |
| `RamMemory` | `RamContents` |
| `FileMemory` | `FileContents` in `contents` under its directory |
| `PostgresMemory` | `PostgresContents` in its schema, through its Marten store |

## Why

You see in one place what an entity is and can do. An application decides once what it stores, and where is different in
a test and in production.

## Consequences

- A feature only sees its own entity. A store is imprinted when it is first asked for.
- On Postgres, a large blob uses a connection of the memory's pool while it streams or uploads. If such blobs use the
  whole pool, every read and commit has to wait.
- Copying a large stored blob takes two connections. `new PostgresContents(connection, schema, poolSize)` has its own
  pool.
- With a replica, raw data is written and read on the primary.

## Rejected

- Contents that name the blobs: three members that only blobs need.
- An `IStores` decorator per entity: every read passes the layers of all entities.
- `RamContents` as the default of the feature: a durable memory would lose its raw data.
- Contents as a parameter of the memory: a feature already has them.

## Measured

A feature that decorates one store, compared to layers that every read passes:

Release, Ram, one worker, fastest and slowest of three runs:

| Operation | Before | After |
| --- | --- | --- |
| point read | 369–497 ns | 180–204 ns |
| read in a new branch | 1,709–3,064 ns | 1,478–1,526 ns |
| five reads in a new branch | 4,526–5,917 ns | 3,087–3,267 ns |
| point read in fresh scopes | 2,696–3,959 ns | 2,570–2,704 ns |
| make four scopes | 2,628–2,858 ns | 2,345–2,546 ns |
| ask kept scopes | 51–58 ns | 44–52 ns |

On File and Postgres, any difference is within the spread of the runs.
