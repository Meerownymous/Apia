---
status: accepted
---

# A class derives from the envelope of its interface

## Decision

A class derives from the envelope of its interface and passes it lambdas or a composed object. SNIP1020_Envelope
enforces this in the build.

- The envelope itself is allowed: it is abstract and named after the interface, such as `StoreEnvelope` for `IStore`.
- A class is allowed if its interface has a generic member, such as `IRecall` or `IStores`.
- This exception ends if there is a class made of lambdas next to the envelope. `IGuard` has `LambdaGuard`, so its
  guards derive from the envelope.

## Why

If a class only has a constructor, you see what it adds and nothing else. A C# lambda has no type parameter, so it can't
implement `Entities<T>()`.

## Consequences

- A call through an envelope costs about 4 ns. Creating one costs a function for each member.
- So whatever wraps an entity is created only once: by `AsRecall`, `TurnTakingStores` and `RevisionNotingStores`.
- A branch starts with small collections, because it only lives for one request.

## Rejected

- A generic member of the envelope that a class overrides: 21,1 ns and 24 bytes a call, like the direct class. You write
  the same method and add a base class.
- A private class nested in the deriving class and passed to the envelope: 26,3 ns a call, and two classes instead of
  one. Only `AsChangeStagingStores` has one ([ADR-0087](0087-a-collection-starts-with-what-it-holds.md)).

## Measured

Release, 2 000 posts, the mean of two runs each, alternating between before and after. "After" also includes
[ADR-0056](0056-a-ram-read-goes-on-in-the-state-it-began-with.md) and
[ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md).

| A call | Before | After |
| --- | --- | --- |
| Ram, point read | 160 ns, 760 B | 101 ns, 464 B |
| Ram, point read within a scope | 236 ns, 1 288 B | 181 ns, 1 112 B |
| Ram, read in a new branch | 1 012 ns, 7 232 B | 885 ns, 5 680 B |
| Ram, new branch | 295 ns, 3 752 B | 150 ns, 1 312 B |
| Ram, save in a new branch | 886 ns, 6 504 B | 740 ns, 4 408 B |
| Ram, save in a new branch within a scope | 1 988 ns, 11 792 B | 1 784 ns, 9 864 B |
| Ram, matching all posts | 78 µs, 88 kB | 38 µs, 8 kB |
| `IStores.Store` | 21 ns, 96 B | 12 ns, 0 B |
| `IStore.Entity` | 63 ns, 424 B | 58 ns, 328 B |
| `IRecall.Entities` | 52 ns, 176 B | 29 ns, 40 B |
| `IAllEntities.Entities`, which a recall asks once for an entity | 24 ns, 120 B | 35 ns, 256 B |
| `IIdentities.Identity` | 12 ns, 40 B | 12 ns, 40 B |
| `IScopes.Scope` | 5 ns, 0 B | 5 ns, 0 B |
| `IScope.CanRead` of an `OwnerScope` | 37 ns, 184 B | 37 ns, 184 B |
| `IGuard.Run` | 18 ns, 0 B | 18 ns, 0 B |
| File, point read | 69 µs, 12,9 kB | 59 µs, 9,8 kB |
| Postgres, point read | 234 µs | 232 µs |
| Postgres, matching | 335 µs | 337 µs |
| Postgres, save and commit | 591 µs | 401 µs |

| Point reads a second | Before | After |
| --- | --- | --- |
| Ram, 1 reader | 5 870 000 | 9 060 000 |
| Ram, 8 readers | 910 000 | 27 900 000 |
| File, 1 reader | 17 300 | 23 600 |
| File, 8 readers | 38 300 | 39 000 |
| Postgres, 1 reader | 4 260 | 4 310 |
| Postgres, 8 readers | 17 200 | 17 300 |
