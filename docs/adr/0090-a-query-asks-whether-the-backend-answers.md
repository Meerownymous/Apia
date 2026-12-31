---
status: accepted
---

# A query asks whether the backend answers

## Decision

`IsBackendReachableQuery` reads one entity of a memory by a new id. It returns true, although there is no such entity.
If the backend doesn't answer, the query throws the failure of the read:

```csharp
await memory.Recall()
    .Projection(new IsBackendReachableQuery<Post>())
```

## Why

A server needs a health check. Without this query, an app opens a second pool to its database and sends `select 1`. That
check can pass while the memory itself can't read, for example because its own pool is used up.

## Consequences

- The check works on every backend and takes the same way as a use case.
- On Postgres it reads one row by its key, through the pool of the memory. The first read of a memory also creates its
  tables, so a health check with a short limit may fail once on a new database.
- A recall may read from a replica. `memory.NewBranch().Recall()` asks the primary.
- Apia references no web framework.
- If the server project may not name an entity, a query of the app wears `ProjectionQueryEnvelope<bool>` around this one.
- A query takes no `CancellationToken`: use `WaitAsync(cancel)`.

## Rejected

- `select 1` in `Apia.Postgres`: it needs a connection of its own, and it says nothing about files.
- A warp for Postgres: it saves the name of an entity, but no round trip, and every other backend needs its own answer.
- False if the backend doesn't answer: the app would lose the reason.
- A new member of `IMemory`: each class of the interface would have to implement it.
