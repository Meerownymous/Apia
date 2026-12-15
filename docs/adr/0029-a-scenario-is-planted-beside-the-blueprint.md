---
status: accepted
---

# A scenario is planted beside the blueprint

## Decision

`Seed<T>` is one entity to start from. `Scenario` is seeds and smaller scenarios as one. Both are `IPlantable`:

- `Stage(branch)` saves into a branch of the caller.
- `Plant(memory)` saves the whole in one commit and answers its outcome.

A seed takes what belongs to its entity as `IBelonging<T>`, so a test names an id once. A scenario that comes up often
is a class wearing `PlantableEnvelope`.

## Why

A test scenario reads as the objects it is made of, and scenarios compose.

The blueprint also builds the production memory, and a save replaces what is stored. So seeds stand beside the
blueprint.

## Consequences

- `Plant` goes through an ordinary branch. It is all or nothing, on every backend alike.
- Of two entities under one id the later one is saved.
- A scenario of seeds reads nothing and answers `Committed`.
- A plantable that reads by id while staging answers `Stale` where that read changed. Nothing is written then.
- `ScenarioTests` holds these on every backend.

## Rejected

- Seeds listed in the blueprint: each start of a durable memory would reset them.
- `Plant` throwing on `Stale`: a commit answers its outcome everywhere in the library.
