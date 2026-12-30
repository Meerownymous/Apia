---
status: accepted
---

# A feature decorates the store of its entity

Amends [ADR-0033](0033-a-memory-is-composed-of-blueprints.md) and
[ADR-0071](0071-a-commit-counts-the-commits-of-each-entity.md).

## Decision

A feature gets the store of one entity and returns it decorated:

```csharp
IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts);
```

`EntityBlueprint` finds its imprint by the kind of entity that is asked for. `ImprintedStores` imprints a store when it
is first asked for, and keeps it.

`PresetObjectSource` has one object from the start. Identities, indexes, blobs and added stores find their own object in
it.

## Why

Each layer had to check on every read whether the requested store was its own. Readers also had to learn an interface
that only contained a cast.

## Consequences

- A feature only sees its own entity. Before, its stores saw every entity of the memory.
- If an application has its own `IFeature`, `IBlueprint` or `ICountedReads`, it needs the new signature. An
  `IObjectSource` must also answer without a state.
- `StickyObjectSource` contains the cast that ties an object to its type.
- A feature imprints a store when it is first asked for, so a commit only creates the stores it needs. If a feature
  throws there, the first read or commit of its entity throws.
- If several callers first ask at the same time, each may imprint a store, and one is kept.
- `EntityScopes` compares and casts by itself: a map took 62–63 ns, compared to 48–51.

## Rejected

- An `IStores` decorator per entity: every read passes the layers of all entities.
- A cast in each class that has a value of its own: about nine classes would be exceptions to our rules.

## Measured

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
