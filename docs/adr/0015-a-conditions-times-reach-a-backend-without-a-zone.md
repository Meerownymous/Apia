---
status: accepted
---

# A condition's times reach a backend without a zone

Amended by [ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md): every value is evaluated, by `ValueResolvingCondition`.

## Decision

A condition may hold a time apart from the entity read. Before the condition goes to a backend, each such time
becomes its clock time, without its kind. A member of the entity, like `post.CreatedAt`, stays as it is. `Memory`
does this for a caller's condition and a scope's alike.

## Why

Npgsql refuses a UTC `DateTime` against Marten's `timestamp without time zone`. Ram and File compare `DateTime` by
ticks and ignore the kind. Ram is the contract, so every backend gives its answer.

## Consequences

- `Entities_Matching_StreamsOnlyEntitiesSatisfyingTheCondition_WhenItNamesAnInstantInUtc` holds all three backends
  to it.
- A time apart from the entity is evaluated once per read: `post.CreatedAt > DateTime.UtcNow` names one instant.

## Rejected

- Refuse the condition: a UTC `DateTime` is the normal .NET instant.
- Filter in process: it reads every entity of the kind
  ([ADR-0013](0013-a-point-read-costs-the-index-and-the-entity.md)).
- Store `DateTimeOffset`, or configure Marten: the stored entities and the store belong to the use case.
