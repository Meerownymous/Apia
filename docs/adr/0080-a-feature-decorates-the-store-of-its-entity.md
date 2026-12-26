---
status: accepted
---

# A feature decorates the store of its entity

Amends [ADR-0033](0033-a-memory-is-composed-of-blueprints.md) and
[ADR-0071](0071-a-commit-counts-the-commits-of-each-entity.md).

## Decision

A feature gets the store of one entity and gives it back decorated:

```csharp
IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts);
```

`EntityBlueprint` finds its imprint by the kind of the entity asked. `ImprintedStores` imprints a store on its first
ask and keeps it.

`PresetObjectSource` has one object from the start. Identities, indexes, blobs and added stores find
their own object in it.

## Why

We do not want each layer to ask on every read whether the store asked for is its own. We do not want a reader to
learn an interface that only holds a cast.

## Consequences

- A feature meets its own entity alone. Before, its stores met every entity of the memory.
- An `IFeature`, `IBlueprint` or `ICountedReads` of an application takes the new signature. An `IObjectSource` also
  answers without a state.
- `StickyObjectSource` holds the cast that ties an object to its type.
- A feature imprints a store when it is first asked for, so a commit makes only the stores it needs.
  A feature that throws there throws at the first read or commit of its entity.
- First asks that race may each imprint a store, and one of these stores is kept.
- `EntityScopes` compares and casts by itself: a map took 62–63 ns, not 48–51.

## Rejected

- An `IStores` decorator per entity: every read passes the layers of all entities.
- A cast in each class that holds a value of its own: about nine classes would stand as exceptions to our rules.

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

File and Postgres show no difference beyond the spread of their runs.
