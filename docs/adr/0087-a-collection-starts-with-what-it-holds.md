# A collection starts with what it holds

Amends [ADR-0003](0003-memory-is-constructed.md): warps, identities and added stores no longer grow through `With`.

## Decision

One warp becomes warps by `AsWarps()`, and `JoinedWarps` makes one of several:

```csharp
new JoinedWarps(
    new PostgresUserFeedWarp(documents)
        .AsWarps(),
    new PostgresPostCountWarp(documents)
        .AsWarps()
)
```

`AsChangeStagingStores` holds the added store of one entity, and `JoinedChangeStagingStores` joins several. Identities
are `EntityIdentities`, joined by `JoinedIdentities`. In each of them the last part that has an answer gives it.

## Why

We want to read a list of warps as the warps it holds. `new EmptyWarps().With(…)` began with an object that answers
nothing, even where a memory has one warp.

The build still ties a warp to the result of its query, for `AsWarps()` knows both.

## Consequences

- `WarpsWithAggregate`, `WarpsWithProjection`, `IdentitiesWith`, `ChangeStagingStoresWith` and their `With` are gone.
- `EmptyWarps` stays for a memory without warps.
- `AsChangeStagingStores` hands its envelope a private class, which
  [ADR-0058](0058-a-class-wears-the-envelope-of-its-interface.md) rejects elsewhere. SNIP1020_Envelope would take it for
  a class of lambdas alone, and a branch asks it once for each entity.
- An added store names its change set and its entity, for C# infers neither from a constructor.

## Rejected

- `With` on a first warp: a memory with one warp would still need another way.
- Warps without `AsWarps()`, as [ADR-0070](0070-a-bundle-lists-its-scopes-flat.md) has it for scopes: each warp would
  need a second class that wraps it.
