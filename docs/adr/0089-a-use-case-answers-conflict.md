---
status: accepted
---

# A use case answers Conflict instead of Stale

## Decision

`Stale` stays inside a use case. If the commit is stale, the use case returns `Conflict`, an empty refusal from Apia:

```csharp
return await branch.Commit() is { Value: Stale }
    ? new Conflict()
    : new Posted(post.PostId);
```

If the use case commits a block, `StaleAsConflict` does the same:

```csharp
memory.Commit(async branch => …)
    .StaleAsConflict()
```

A decorator that runs a use case once more asks for `Conflict`.

## Why

`Stale` names each changed entity with its type and its id. If a use case returns it, Bob's app can learn the ids of
Ada's posts. No internal data should leave a use case, and all the caller needs to know is that somebody was faster.

## Consequences

- `Commit` of a branch still returns `Stale`, because the use case may need to know what changed.
- Every app has the same refusal, and none declares its own.
- `Conflict` is empty, so `snippers.exceptions` lists it for SNIP1008_EmptyObject.
- A test that wants to see what changed commits a branch itself.
- If we use the class `Conflict` of ASP.NET in the same file, we write out the namespace of one of them.

## Rejected

- `Stale` without its changes: then a use case can't tell what changed either.
- A refusal of its own in each app: every app would write the same record.
- `Outdated` as its name: developers know this case as a conflict, from optimistic concurrency and from HTTP 409.
