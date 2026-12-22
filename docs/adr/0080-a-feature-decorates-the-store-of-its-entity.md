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

`PresetKindValues` holds one value under its kind from the start. Identities, indexes, scopes, blobs and added stores
find their own value in it.

## Why

We do not want each layer to ask on every read whether the store asked for is its own. We do not want a reader to
learn an interface that only holds a cast.

## Consequences

- A feature meets its own entity alone. Before, its stores met every entity of the memory.
- An `IFeature`, `IBlueprint` or `ICountedReads` of an application takes the new signature. An `IKindValues` gains
  `KeptValue`.
- `KeptKindValues` holds the one cast that ties a value to its kind.
- A feature imprints a store when it is first asked for, so a commit makes only the stores it needs.
  A feature that throws there throws at the first read or commit of its entity.
- First asks that race may each imprint a store, and one of these stores is kept.
- Scopes cost more to make and to ask, because each holds a small map.

## Rejected

- One `IStores` decorator for each entity: every read passes the layers of all entities.
- A cast in each class that holds a value of its own: about nine classes would stand as exceptions to our rules.

## Measured

Release, Ram, one worker, fastest and slowest of three runs:

| Operation | Before | After |
| --- | --- | --- |
| point read | 331–380 ns | 173–223 ns |
| read in a new branch | 1,484–1,500 ns | 1,309–1,402 ns |
| five reads in a new branch | 3,708–4,127 ns | 2,724–3,038 ns |
| point read in fresh scopes | 2,394–2,440 ns | 2,280–2,531 ns |
| make four scopes | 2,250–2,424 ns | 2,517–2,676 ns |
| ask kept scopes | 48–51 ns | 62–63 ns |

File and Postgres show no difference beyond the spread of their runs.
