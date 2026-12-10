---
status: accepted
---

# A condition's times reach a backend without a zone

Before a condition goes to a backend, every time in it that stands apart from the entity read is
restated as its clock time, its kind dropped. A member of the entity, like `post.CreatedAt`, stays as it
is. This happens in `Memory`, for a caller's condition and a scope's alike.

## Why

Npgsql refuses a UTC `DateTime` against Marten's `timestamp without time zone`. Ram and File compare
`DateTime` by ticks and ignore the kind. Ram is the contract, so every backend gives its answer.

## Consequences

- `Entities_Matching_StreamsOnlyEntitiesSatisfyingTheCondition_WhenItNamesAnInstantInUtc` pins it on all
  three backends.
- A standalone time is evaluated once per read: `post.CreatedAt > DateTime.UtcNow` names one instant.
- [ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md) widened this to every value
  (`ValueResolvingCondition`).

## Considered Options

- Refuse the condition — a UTC `DateTime` is the normal .NET instant.
- Filter in process — reads the whole type (ADR-0013).
- Store `DateTimeOffset`, or configure Marten — the stored types and the store are the use case's.
