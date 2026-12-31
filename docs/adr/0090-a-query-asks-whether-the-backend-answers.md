---
status: accepted
---

# A query asks whether the backend answers

## Decision

`IsBackendReachableQuery` asks a memory for an entity by a new id. There is none, and the query returns true.
If the backend doesn't answer, the query throws the failure of the read:

```csharp
await memory.Recall()
    .Projection(new IsBackendReachableQuery<Post>())
```

## Why

Without it, an app opens a second pool for its health check and sends `select 1`. That check can pass
while the memory itself can't read, for example if its own pool is used up.

## Consequences

- The check works on every backend, without a web framework.
- On Postgres it looks for one key, through the pool of the memory. The first read of a memory also creates its tables,
  so a health check with a short limit may fail once on a new database.
- If a database is dropped and created again, the query throws until the app restarts, like every read.
- On files it throws if the directory can't be read. A deleted directory returns true, because a read creates it again.
- A recall may read from a replica. `memory.NewBranch().Recall()` asks the primary.
- A server project that may name no entity needs a query of the app around this one.
- A query takes no `CancellationToken`: use `WaitAsync(cancel)`.

## Rejected

- `select 1` in `Apia.Postgres`: it needs a connection of its own.
- A warp for Postgres: it saves the name of an entity, but no round trip.
- False if the backend doesn't answer: the app would lose the reason.
- A new member of `IMemory`: each class would have to implement it.
