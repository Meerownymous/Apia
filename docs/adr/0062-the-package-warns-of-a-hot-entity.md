---
status: accepted
---

# The package warns of a hot entity

## Decision

The package of Apia brings the analyzer `Apia.Modelling`. APIA7001 warns where a `with` gives a saved entity a number
or a collection made from its own old value:

```csharp
post with { Likes = post.Likes + 1 }
post with { LikedBy = [..post.LikedBy, reader] }
```

The message names both ways out: one entity for each event, or one for each unit of a limited supply.

## Why

Apia warns the consumers of the library of a wrong model. A hot entity compiles and passes its tests, and every backend
answers it with `Stale` once many change it. The build tells the consumer while the model is still easy to change.

## Consequences

- It is a warning. A cart that its owner alone fills is right as it is, and the project suppresses the warning there.
- The analyzer sees the shape of a `with` alone. A status that many set at once passes, and so does a copy through
  `new Post(…)`.
- The backends hand the analyzer on, so a project that names `Apia.Postgres` alone gets it.

## Rejected

- Hot entities named at the composition: the marker would make the hot entity official, and a kind of entity is never
  hot as a whole.
- The rule in `Apia.Rules`: that project holds the style of this repo.
- An error: the analyzer cannot count the writers.

## Measured

Three language models wrote nine use cases each, from the README without its section on modelling.

| What they wrote | Warnings |
| --- | --- |
| Five hot changes: likes up and down, three times a stock | 5 |
| Two carts with one writer each | 2 |
| Every other change, such as a rename or a task done | 0 |
