---
status: accepted
---

# A memory is composed of blueprints

Amended by [ADR-0083](0083-a-memory-brings-the-contents-of-its-blobs.md): a memory brings the contents of its blobs.

Amended by [ADR-0080](0080-a-feature-decorates-the-store-of-its-entity.md): a feature decorates the store of its entity.

## Decision

A memory takes one `EntityBlueprint<T>` for each entity. The blueprint names the entity's id and its features.

```csharp
var blobs = new BlobFeature(new FileContents("shop/pictures"));

new FileMemory(
    "shop",
    new EntityBlueprint<Post>(post => post.PostId),
    new EntityBlueprint<Poster>(poster => poster.PosterId, blobs),
    new EntityBlueprint<Scan>(scan => scan.ScanId, blobs)
);
```

`IFeature` adds to a memory what an entity has beyond being stored. One feature serves any entity and is shared between
blueprints. `BlobFeature` is the first: it lays a `BlobMemory<T>` of
[ADR-0025](0025-a-blob-streams-its-own-raw-data.md) inside the memory.

## Why

What an entity is and what it can do are in one place, and the caller composes one memory. A `BlobMemory` around a
memory asked for the warps twice, for the identity of `BlobHead<T>` and for one wrapping per blob.

## Consequences

- `IBlueprint` is one entity, as an `EntityBlueprint<T>`, or several, as a `JoinedBlueprint`.
- A class wearing `BlueprintEnvelope` lists the blueprints of an application for every backend.
- Blueprints stand last, behind the warps and the added stores.
- The details of a blob hold its id, as every entity does.
- `RamContents` beside a durable memory lose the raw data with the process, and the entities that name it stay.
- A feature decorates the store of its entity alone
  ([ADR-0080](0080-a-feature-decorates-the-store-of-its-entity.md)).
- Amends [ADR-0003](0003-memory-is-constructed.md),
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) and
  [ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md).

## Rejected

- Contents that name the blobs, `new FileContents("shop/pictures").With<Poster>()`: three members that serve blobs
  alone.
- Contents alone: the entity behind `AsBlob<T>` would be found by reflection.
- A second kind of feature settled now: one example is too few to shape the interface by.
