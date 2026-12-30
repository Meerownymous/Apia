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

An `IFeature` gives an entity something beyond being stored. One feature works for any entity, and blueprints can share
it. `BlobFeature` is the first: it puts a `BlobMemory<T>` of [ADR-0025](0025-a-blob-streams-its-own-raw-data.md) inside
the memory.

## Why

You see in one place what an entity is and can do, and you compose one memory. With a `BlobMemory` around a memory, you
had to pass the warps twice, add the identity of `BlobHead<T>` and wrap once per blob.

## Consequences

- An `IBlueprint` is one entity, as an `EntityBlueprint<T>`, or several, as a `JoinedBlueprint`.
- A class that derives from `BlueprintEnvelope` lists the blueprints of an application for every backend.
- Blueprints come last, after the warps and the added stores.
- The details of a blob contain its id, like every entity.
- If you use `RamContents` with a durable memory, the raw data is lost with the process. The entities that name it stay.
- A feature only decorates the store of its own entity
  ([ADR-0080](0080-a-feature-decorates-the-store-of-its-entity.md)).
- Amends [ADR-0003](0003-memory-is-constructed.md),
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) and
  [ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md).

## Rejected

- Contents that name the blobs, `new FileContents("shop/pictures").With<Poster>()`: three members that only blobs need.
- Only the contents: we'd need reflection to find the entity behind `AsBlob<T>`.
- Designing for a second kind of feature now: one example is too few to shape the interface.
