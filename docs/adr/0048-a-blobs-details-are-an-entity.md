---
status: accepted
---

# A blob's details are an entity

Amended by [ADR-0091](0091-raw-data-arrives-in-parts.md): a location names an open upload.

## Decision

A store keeps a blob as two entities with the same id:

- Its details, stored as their own type. You read and search them through `Entities<Poster>()`, and scope them with an
  `IScope<Poster>`.
- Its location, `BlobLocation<T>(Id, CompleteLocations, AwaitedLocations, DetailsFingerprint)`: where the raw data is, and the hash of the details'
  JSON.

A branch writes both in one commit. A blob is read as `IBlob<T>`.

## Why

A scope over a blob couldn't state its condition. `blob.Details()` is a call, and a condition can only read members. If
the details are stored as their own type, a condition can read them.

## Consequences

- If you save only the details, they replace those of their blob, and its raw data stays.
- If you delete only the details, the blob and its raw data are deleted too.
- If you save a location with other details than the blob has, it throws: "Read the blob again".
- A scope over the details also applies to their blobs.
- Several blobs can belong to one entity if their details name it.
- `Matching` on `Entities<IBlob<T>>()` throws.
- Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md).

## Rejected

- Deriving the location from the blob's id: a stale commit would destroy committed raw data.
- Reading the location together with the details: every read would pay for it.
- Rewriting the condition over the blob to the head: that takes an expression visitor.
- A blob names the entities it belongs to: visibility would need a join.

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
