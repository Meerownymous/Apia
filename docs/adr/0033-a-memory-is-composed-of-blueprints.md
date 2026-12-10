---
status: accepted
---

# A memory is composed of blueprints

A memory takes one `EntityBlueprint<T>` for each entity type, which names the type's id and the features it has:

```csharp
var blobs = new BlobFeature(new FileContents("shop/pictures"));

new FileMemory(
    "shop",
    new EntityBlueprint<Post>(post => post.PostId),
    new EntityBlueprint<Poster>(poster => poster.PosterId, blobs),
    new EntityBlueprint<Scan>(scan => scan.ScanId, blobs)
);
```

`IFeature` adds to a memory what a type has beyond being stored. `EntityBlueprint<T>` hands its type on as a type
argument, so a feature serves any type and is shared between blueprints. `BlobFeature` is the first: it lays a
`BlobMemory<T>` of [ADR-0025](0025-a-blob-streams-its-own-raw-data.md) inside the memory, and the type is saved and
read as `AsBlob<T>`.

## Why

What a type is and what it can do stand in one place, and the caller composes one memory. A `BlobMemory` around a
memory asked for the warps twice, for the identity of `BlobHead<T>` and for one wrapping per blob type.

## Consequences

- `IBlueprint` is one entity type, as an `EntityBlueprint<T>`, or several, as a `JoinedBlueprint`, and a class wearing `BlueprintEnvelope` lists
  those of an application for every backend.
- Blueprints stand last, behind the warps and the specialised stores.
- The details of a blob hold its id, as every entity does: `new Poster(id, "Night")`, and `AsBlob<T>` takes the
  details and the content.
- The contents of a feature lie wherever the composition puts them, each type's in its own place. The entities of
  a memory lie in that memory alone, since its commit is one transaction; raw data becomes reachable with the head
  that names it, so it needs no part in that transaction.
- `RamContents` beside a durable memory lose the raw data with the process, while the heads naming it stay.
- `IIdentities` is what a backend reads the ids from, and blueprints state it.
- Amends [ADR-0003](0003-memory-is-constructed.md) and
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): a memory takes blueprints where it
  took identities. Amends [ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md): `ITheoryMemory` builds
  a memory from `IBlueprint`, and the tests' own `Blueprint` is gone.

## Considered Options

- Contents that name the blob types, `new FileContents("shop/pictures").With<Poster>()` — an interface of three
  members that serves blobs alone.
- Contents alone — the type behind `AsBlob<T>` would have to be found by reflection.
- Features of the second kind settled now, such as a search by place — every backend answers it in its own way, as
  a warp does, and one example is too few to shape the interface by.
