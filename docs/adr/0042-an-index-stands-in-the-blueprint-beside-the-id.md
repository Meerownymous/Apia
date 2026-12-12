---
status: accepted
---

# An index stands in the blueprint beside the id

An entity's blueprint names the members a memory finds it by, beside its id:

```csharp
new EntityBlueprint<Follow>(
    new FollowIdentity(),
    new EntityIndexes<Follow>(
        follow => follow.FollowedId,
        follow => new { follow.FollowerId, follow.FollowedId }
    ),
    new BlobFeature(contents)
)
```

Each argument of `EntityIndexes<T>` is one index: a member, or several as an anonymous object, whose order is the order
of the columns. An index carries no uniqueness and takes a member of any kind. `IBlueprint` answers `Indexes()` beside
`Identities()`, and `ImprintedMemory` hands both to the backend, as the identities reach it today
([ADR-0031](0031-an-identity-reaches-a-backend-as-an-expression.md)). `IFeature` stays as it is.

A Postgres memory composed from a connection string lays each index out in Marten. Composed from a document store it
keeps that store's settings, as it does for the ids ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
Ram and File use the indexes where a measurement of `Matching` on an indexed member shows the scan costs.

## Why

Every read path of the social network example beyond a read by id narrows by one member, and a Postgres memory of a
connection string offered no way to index it. The member an entity is asked by is a fact of the entity, as its id is,
and the blueprint already carries that fact to every backend. A Postgres argument of its own repeated every indexed
member beside the blueprint, the way every id was repeated before ADR-0027.

An index changes only how fast a memory answers, so every backend answers the same with it or without it
([ADR-0005](0005-every-backend-behaves-the-same.md)).

## Consequences

- "Index" names both the member indexes and the index of ids that File keeps; File's `IEntityIndex` takes a name that
  says it indexes the id.
- `IdentityEnvelope<T>` takes an expression, so an identity written as a class is a member identity and a Postgres
  memory of a connection string keeps its entity (#96).
- A memory reports no missing index. `README.md` advises indexing every member a condition narrows by.

## Considered Options

- `MemberIndexingPolicy<T>`, a Marten `IDocumentPolicy` handed to the Postgres constructor — Marten reaches the
  signature, and every indexed member stands a second time beside the blueprint.
- An index as an `IFeature` — a feature serves any entity and is typed only when it is imprinted, so an index of one
  entity placed in the blueprint of another compiles.
- A unique index — Postgres refuses a duplicate where Ram and File keep it; uniqueness is a requirement of a use case.
- Postgres indexing a member at its first `Matching` — a read changes the schema.
- A warning at a read on a member without an index — a check on every read for what is advice.
