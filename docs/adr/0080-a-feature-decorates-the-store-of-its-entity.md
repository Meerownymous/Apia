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

`EntityBlueprint` keeps this work under the type of its entity. `ImprintedStores` imprints a store on its first ask
and keeps it.

`PresetKindValues` holds one value under its type from the start. Identities, indexes, scopes, blobs and added stores
find their own value in it.

## Why

We do not want each layer to ask on every read whether the store asked for is its own. We do not want a reader to
learn an interface that only holds a cast.

## Consequences

- A feature meets its own entity alone. Before, its stores met every entity of the memory.
- An `IFeature` or `IBlueprint` of an application takes the new signature.
- `KeptKindValues` holds the one cast that ties a value to its type.
- A feature imprints a store when it is first asked for, so a commit makes only the stores it needs.

## Rejected

- One `IStores` decorator for each entity: every read passes the layers of all entities.
- A cast in each class with a value of its own: about nine places give way to a rule.
