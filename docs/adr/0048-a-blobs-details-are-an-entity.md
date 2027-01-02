---
status: accepted
---

# A blob's details are an entity

## Decision

A blob has details and opens its raw data as a stream. It is saved, read and scoped as `IBlob<T>`. A store keeps it as
two entities with the same id, and a branch writes both in one commit:

- Its details, stored as their own type. You read and search them through `Entities<Poster>()`, and scope them with an
  `IScope<Poster>`.
- Its location, `BlobLocation<T>(Id, Pieces, DetailsFingerprint)`: where the raw data is, and the hash of the details'
  JSON.

The raw data goes into an `IContents` when the branch saves the blob. Nobody can reach it before the commit.

## Why

A condition can only read members. If the details are stored as their own type, the condition of a scope can read them.

## Consequences

- If you save only the details, they replace those of their blob, and its raw data stays. If you delete only the
  details, the whole blob is deleted.
- If you save a location with other details than the blob has, it throws: "Read the blob again".
- A stale commit removes what its branch staged. A successful one removes raw data that no blob names anymore.
- `Matching` on `Entities<IBlob<T>>()` throws.

## Rejected

- A record with a stream member: no store can serialize it.
- Deriving the location from the blob's id: a stale commit would destroy committed raw data.
- Looking up the replaced blob at commit: racing commits left raw data behind.
- Reading the location with the details: every read would pay for it.

## Format

- Postgres keeps raw data in `apia_contents` of the memory's schema, one row per 64 KiB part.
- File writes raw data under 80 KiB through to the drive. The flush of the commit empties the drive's cache.
- A stored blob knows its length and can seek to any offset, so a web application can answer range requests. On
  Postgres, a seek reads again from the part that contains its offset.
- Replaced raw data is removed after the commit. If a reader is still streaming it, the reader is told to read the blob
  again.

## Measured

2 000 blobs of 1 KiB, before → after, milliseconds:

| Backend | Commit | Details read | Read and streamed |
|---|---|---|---|
| Ram | 28 → 32 | 3 → 3 | 4 → 14 |
| File | 412 → 440 | 301 → 308 | 390 → 676 |
| Postgres | 2 044 → 2 230 | 1 083 → 1 000 | 1 772 → 2 883 |

Postgres, once the location is read next to the details and the first row of the raw data includes its length:

- 2 000 blobs, each read by id and streamed: 3 335 → 1 974 ms.
- Opening and reading the raw data alone: 1 677 → 918 ms.

### Raw data

- Several commits replace one blob at once. If the replaced blob is looked up at commit, all succeed, but 308 of 320 on
  Postgres leave raw data behind. If it is read through the branch, one succeeds and the others answer Stale.
- File, 1000 blobs of 4 KiB on macOS: 0.14 s, against 4 s with a flush for each.
