---
status: accepted
---

# A blob streams its own raw data

Amended by [ADR-0047](0047-a-type-argument-is-an-interface-or-a-record.md): a blob is saved, read and scoped as `IBlob<TDetails>`.
Amended by [ADR-0048](0048-a-blobs-details-are-an-entity.md): the head splits into details, an entity, and the location.
Amended by [ADR-0083](0083-a-memory-brings-the-contents-of-its-blobs.md): a memory brings the contents of its blobs.

## Decision

A blob is `AsBlob<TDetails>`, behind `IBlob<TDetails>`. It gives the details and opens the raw data as a
stream. A composition gives the blueprint of the details a `BlobFeature`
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

| Part | Has | Kept |
| --- | --- | --- |
| Head, `BlobHead<TDetails>` | id, details, location of the raw data | in the backend's store, versioned and committed like every entity |
| Raw data | the bytes | in the given `IContents`, written in bounded chunks as the branch saves the blob |

The location is reachable once its head commits ([ADR-0008](0008-four-seams-one-transaction.md)).
`BlobMemory<TDetails>` saves the head as an entity.

## Why

The raw data belongs to the blob, so the blob streams it. A serializer handles values only, so the head
is a record.

## Consequences

- A stale or failed commit removes what its branch staged. A successful commit removes raw data left unnamed.

## Rejected

- `Blob<T>` as a record with an `IContent`: a record with behaviour.
- A record with a stream member: no store can serialize it.
- Blobs kept by the stores: every branch and staging would pass them on.
- A `BlobMemory` the caller adds: it takes warps and identity twice.
- The replaced blob looked up at commit: racing commits left raw data behind.
- Raw data addressed by id alone: a scope decides by the details.

## Format

- Postgres keeps raw data in `apia_contents` of the memory's schema, one row per 64 KiB part.
- File writes raw data under 80 KiB through to the drive. The flush of the commit empties the drive's cache.
- A stored blob streams with its length known and seeks to any offset, so a web application answers range requests.
  On Postgres a seek reads again from the part its offset is in.
- Replaced raw data is removed after the commit. A reader still streaming it is told to read the blob again.

## Measured

- Commits replace one blob at once. With the replaced blob looked up at commit, all succeed. 308 of 320 on
  Postgres leave raw data behind. Read through the branch, one succeeds and the others answer Stale.
- File, 1000 blobs of 4 KiB on macOS: 0.14 s, against 4 s with a flush for each.
