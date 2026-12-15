---
status: accepted
---

# A class wears the envelope of its interface

## Decision

A class derives from the envelope of its interface and hands it lambdas or a composed object. APIA1020 holds the build
to it.

- The envelope itself passes: it is abstract and named for the interface, `StoreEnvelope` for `IStore`.
- A class whose interface has a generic member passes, such as one of `IRecall` or `IStores`.
- That ends where a class of lambdas stands beside the envelope. `IGuard` has `LambdaGuard`, so its guards wear the
  envelope.

## Why

A class made of its constructor alone shows what it adds and nothing else. A C# lambda has no type parameter, so it
states no `Entities<T>()`.

## Consequences

- A call through an envelope costs about 4 ns. Making one costs a function for each member.
- What stands around an entity is therefore made once: by `AsRecall`, `TurnTakingStores` and `RevisionNotingStores`.
- A branch begins with small collections, for it lives for one request.

## Rejected

- A generic member of the envelope that a class overrides: 21,1 ns and 24 bytes a call, as the direct class. It writes
  the same method and adds a base class.
- A private class nested in the wearer, handed to the envelope: 26,3 ns a call, and two classes for one.

## Measured

Release, 2 000 posts, the median of several runs; on Postgres the mean of two such medians.

| A call | Before | After |
| --- | --- | --- |
| Ram, point read | 154 ns, 760 B | 123 ns, 624 B |
| Ram, point read within a scope | 231 ns, 1 288 B | 202 ns, 1 272 B |
| Ram, read in a new branch | 963 ns, 7 232 B | 847 ns, 5 872 B |
| Ram, new branch | 268 ns, 3 752 B | 138 ns, 1 312 B |
| Ram, save in a new branch | 846 ns, 6 504 B | 676 ns, 4 408 B |
| Ram, save in a new branch within a scope | 1 889 ns, 11 792 B | 1 805 ns, 11 240 B |
| `IStores.Store` | 20 ns, 96 B | 8 ns, 0 B |
| `IStore.Entity` | 65 ns, 424 B | 53 ns, 328 B |
| `IRecall.Entities` | 49 ns, 176 B | 30 ns, 40 B |
| `IAllEntities.Entities`, which a recall asks once for an entity | 24 ns, 120 B | 34 ns, 256 B |
| `IIdentities.Identity` | 12 ns, 40 B | 11 ns, 40 B |
| `IScopes.Scope` | 5 ns, 0 B | 5 ns, 0 B |
| `IScope.Includes` of an `OwnerScope` | 37 ns, 184 B | 34 ns, 184 B |
| `IGuard.Run` | 18 ns, 0 B | 18 ns, 0 B |
| File, point read | 72 µs | 69 µs |
| Postgres, point read | 249 µs | 240 µs |
| Postgres, matching | 336 µs | 349 µs |
| Postgres, save and commit | 592 µs | 590 µs |

| Point reads a second | Before | After |
| --- | --- | --- |
| Ram, 1 reader | 6 483 000 | 7 541 000 |
| Ram, 8 readers | 1 009 000 | 1 093 000 |
| File, 1 reader | 15 300 | 15 400 |
| File, 8 readers | 30 800 | 33 300 |
| Postgres, 1 reader | 4 110 | 4 100 |
| Postgres, 8 readers | 16 700 | 16 800 |
