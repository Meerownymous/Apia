---
status: accepted
---

# Times in a condition reach a backend without a time zone

Amended by [ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md): every value is evaluated, by `ValueResolvingCondition`.

## Decision

A condition may contain a time that doesn't come from the entity. Before the condition goes to a backend, each such time
becomes its clock time, without its kind. A member of the entity, like `post.CreatedAt`, stays as it is. `Memory` does
this for the condition of a caller and of a scope.

## Why

Npgsql refuses to compare a UTC `DateTime` with Marten's `timestamp without time zone`. Ram and File compare `DateTime`
by ticks and ignore the kind. Ram is the contract, so every backend gives the same answer as Ram.

## Consequences

- `Entities_Matching_StreamsOnlyEntitiesSatisfyingTheCondition_WhenItNamesAnInstantInUtc` checks this on all three
  backends.
- A time that doesn't come from the entity is evaluated once per read: `post.CreatedAt > DateTime.UtcNow` uses the same
  instant for every entity.

## Rejected

- Refuse the condition: a UTC `DateTime` is the normal way to write an instant in .NET.
- Filter in process: it reads every entity of the kind
  ([ADR-0013](0013-a-point-read-costs-the-index-and-the-entity.md)).
- Store `DateTimeOffset`, or configure Marten: the stored entities and the store belong to the use case.
