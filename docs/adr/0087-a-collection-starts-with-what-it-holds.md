# A collection starts with what it holds

Amends [ADR-0003](0003-memory-is-constructed.md): warps, identities and added stores no longer grow through `With`.

## Decision

`AsWarps()` turns one warp into warps, and `JoinedWarps` joins several:

```csharp
new JoinedWarps(
    new PostgresUserFeedWarp(documents)
        .AsWarps(),
    new PostgresPostCountWarp(documents)
        .AsWarps()
)
```

`AsChangeStagingStores` contains the added store of one entity, and `JoinedChangeStagingStores` joins several.
Identities are `EntityIdentities`, joined by `JoinedIdentities`. In each of them, the last part that has an answer gives
it.

## Why

When we read a list of warps, we want to see the warps in it. `new EmptyWarps().With(…)` began with an object that
answers nothing, even if a memory has just one warp.

The build still ties a warp to the result of its query, because `AsWarps()` knows both.

## Consequences

- `WarpsWithAggregate`, `WarpsWithProjection`, `IdentitiesWith`, `ChangeStagingStoresWith` and their `With` are gone.
- `EmptyWarps` stays for a memory without warps.
- `AsChangeStagingStores` passes a private class to its envelope, which
  [ADR-0058](0058-a-class-wears-the-envelope-of-its-interface.md) rejects elsewhere. Without it, SNIP1020_Envelope would
  take `AsChangeStagingStores` for a class made only of lambdas. A branch asks it once for each entity.
- An added store names its change set and its entity, because C# infers neither from a constructor.

## Rejected

- `With` on a first warp: a memory with one warp would still need another way.
- Warps without `AsWarps()`, as [ADR-0070](0070-a-bundle-lists-its-scopes-flat.md) does for scopes: each warp would need
  a second class that wraps it.
