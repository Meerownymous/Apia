---
status: accepted
---

# A blob streams its own raw data

Amended by [ADR-0047](0047-a-type-argument-is-an-interface-or-a-record.md): a blob is saved, read and scoped as `IBlob<TDetails>`.
Amended by [ADR-0048](0048-a-blobs-details-are-an-entity.md): the head is split into the details, which are an entity,
and the location.
Amended by [ADR-0083](0083-a-memory-brings-the-contents-of-its-blobs.md): a memory brings the contents of its blobs.
Amended by [ADR-0091](0091-an-app-only-saves-a-blob.md): the raw data of a blob may come in pieces.

## Decision

A blob is an `AsBlob<TDetails>`, used through `IBlob<TDetails>`. It has the details and opens the raw data as a stream.
A composition gives the blueprint of the details a `BlobFeature`
([ADR-0033](0033-a-memory-is-composed-of-blueprints.md)):

```csharp
new FileMemory(
    "data",
    new EntityBlueprint<Poster>(
        poster => poster.PosterId,
        new BlobFeature(new FileContents("posters"))
    )
)
```

A store keeps a blob as two parts:

| Part | Contains | Where it is stored |
| --- | --- | --- |
| Head, `BlobHead<TDetails>` | id, details, location of the raw data | in the backend's store, versioned and committed like every entity |
| Raw data | the bytes | in the given `IContents`, written in chunks of limited size when the branch saves the blob |

The location can only be reached once its head is committed ([ADR-0008](0008-four-seams-one-transaction.md)).
`BlobMemory<TDetails>` saves the head as an entity.

## Why

The raw data belongs to the blob, so the blob streams it. A serializer can only handle values, so the head is a record.

## Consequences

- If a commit is stale or fails, it removes what its branch staged. If it succeeds, it removes raw data that no head
  points to anymore.

## Rejected

- `Blob<T>` as a record with an `IContent`: a record would have behaviour.
- A record with a stream member: no store can serialize it.
- Blobs managed by the stores: every branch and staging would have to pass them on.
- A `BlobMemory` that the caller adds: the caller would have to pass warps and identity twice.
- Look up the replaced blob at commit: racing commits left raw data behind.
- Find raw data only by its id: a scope needs the details to decide.

## Format

- Postgres keeps raw data in `apia_contents` of the memory's schema, one row per 64 KiB part.
- File writes raw data under 80 KiB through to the drive. The flush of the commit empties the drive's cache.
- A stored blob knows its length and can seek to any offset, so a web application can answer range requests. On
  Postgres, a seek reads again from the part that contains its offset.
- Replaced raw data is removed after the commit. If a reader is still streaming it, the reader is told to read the blob
  again.

## Measured

- Several commits replace one blob at once. If the replaced blob is looked up at commit, all succeed, but 308 of 320 on
  Postgres leave raw data behind. If it is read through the branch, one succeeds and the others answer Stale.
- File, 1000 blobs of 4 KiB on macOS: 0.14 s, against 4 s with a flush for each.
