---
status: accepted
---

# A scenario is planted beside the blueprint

`Seed<T>` is one entity to start from, and `Scenario` is seeds and smaller scenarios as one. Both are
`IPlantable`: `Stage(branch)` saves into a branch of the caller's, and `Plant(memory)` saves the whole in one
commit and answers it.

A seed takes what belongs to its entity as `IBelonging<T>`, which makes its own plantable from the owner, so a
test names an id once. A scenario that comes up often is a class of its own wearing `PlantableEnvelope`.

## Why

A test scenario reads as the objects it is made of, and scenarios compose.

Seeds stand beside the `Blueprint` of [ADR-0028](0028-a-blueprint-is-built-in-a-storage.md). The blueprint
also builds the production memory, and a save replaces what is stored, so seeds held there would reset real
data at every start on File or Postgres.

## Consequences

- `Plant` goes through an ordinary branch, so it is all or nothing and holds on every backend alike.
- Of two entities under one id the later one is saved.
- Saving reads nothing, so a scenario of seeds answers `Committed`. A plantable that reads by id while
  staging answers `Stale` where that read changed before the commit, with nothing written.
- `ScenarioTests` holds these on every backend.

## Considered Options

- Seeds listed in the blueprint — each start of a durable memory would reset them.
- `Plant` throwing on `Stale` — a commit answers its outcome everywhere in the library.
