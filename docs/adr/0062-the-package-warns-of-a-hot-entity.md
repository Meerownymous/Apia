---
status: accepted
---

# The package warns about a hot entity

Amended by [ADR-0094](0094-the-rules-of-terms-ship-as-two-packages.md): `Apia.Snippers` also serves apps, as two packages.

## Decision

The Apia package includes the analyzer `Apia.Modelling`. APIA7001_AccumulatingMember warns if a `with` gives a saved
entity a number or a collection that is made from its own old value:

```csharp
post with { Likes = post.Likes + 1 }
post with { LikedBy = [..post.LikedBy, reader] }
```

The message names both ways out: one entity for each event, or one for each unit of a limited supply.

## Why

Apia warns the users of the library about a wrong model. A hot entity compiles and passes its tests. But once many
people change it at the same time, every backend answers with `Stale`. The build tells you while the model is still easy
to change.

## Consequences

- It is only a warning. A cart that only its owner fills is fine as it is, so the project suppresses the warning there.
- The analyzer only looks at the shape of a `with`. It doesn't report a status that many people set at once, or a copy
  through `new Post(…)`.
- The backends pass the analyzer on, so a project that only references `Apia.Postgres` gets it too.

## Rejected

- Marking hot entities where the memory is composed: the marker would make the hot entity official, and a kind of entity
  is never hot as a whole.
- The rule in `Apia.Snippers`: an app has to install it, and every app needs this warning.
- An error: the analyzer cannot count how many people write.

## Measured

Three language models wrote nine use cases each. They had the README without its section on modelling.

| What they wrote | Warnings |
| --- | --- |
| Five hot changes: likes up and down, three times a stock | 5 |
| Two carts with one writer each | 2 |
| Every other change, such as a rename or a task done | 0 |
