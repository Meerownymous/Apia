---
status: accepted
---

# A scenario is planted separately from the blueprint

## Decision

`Seed<T>` is one entity to start from. `Scenario` combines seeds and smaller scenarios. Both are `IPlantable`:

- `Stage(branch)` saves into a branch that the caller provides.
- `Plant(memory)` saves everything in one commit and returns its outcome.

A seed takes the entities that belong to its own as `IBelonging<T>`, so a test only writes an id once. If you need a
scenario often, make it a class that derives from `PlantableEnvelope`.

## Why

You can see in a test which objects a scenario is made of, and you can combine scenarios.

The blueprint also builds the production memory, and a save replaces what is stored. So seeds are kept out of the
blueprint.

## Consequences

- `Plant` uses an ordinary branch. It is all or nothing, on every backend.
- If two entities have the same id, the later one is saved.
- A scenario of seeds reads nothing and returns `Committed`.
- If a plantable reads by id while it stages, and that read has changed, it returns `Stale`. Nothing is written then.
- `ScenarioTests` checks all of this on every backend.

## Rejected

- Seeds in the blueprint: a durable memory would be reset at each start.
- `Plant` throws on `Stale`: everywhere else in the library, a commit returns its outcome.
