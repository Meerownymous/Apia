---
status: accepted
---

# A blob's details are an entity

## Decision

A store keeps a blob as two entities of the same id:

- its details, stored as themselves: read and searched through `Entities<Poster>()`, scoped by an
  `IScope<Poster>`;
- its location, `BlobLocation<T>(Id, Location, DetailsFingerprint)`: where the raw data lies, and the hash of the
  details' JSON.

A branch writes both in one commit. A blob is read as `IBlob<T>`.

## Why

A scope over a blob had nothing to state its condition with. `blob.Details()` is a call, and a condition reads members
alone. Stored as themselves, the details carry a condition.

## Consequences

- Details saved alone replace those of their blob and keep its raw data.
- Details deleted alone delete their blob and its raw data.
- A location saved with other details than the blob holds throws: "Read the blob again".
- A scope over the details holds for their blobs.
- Several blobs hang on one entity through details that name it.
- `Matching` on `Entities<IBlob<T>>()` throws.
- Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md).

## Rejected

- The location derived from the blob's id: a stale commit destroys committed raw data.
- The location read with the details: every read pays for it.
- The condition over the blob rewritten onto the head: an expression visitor.
- A blob naming the entities it belongs to: visibility becomes a join.

## Measured

2 000 blobs of 1 KiB, before → after, milliseconds:

| Backend | Commit | Details read | Read and streamed |
|---|---|---|---|
| Ram | 28 → 32 | 3 → 3 | 4 → 14 |
| File | 412 → 440 | 301 → 308 | 390 → 676 |
| Postgres | 2 044 → 2 230 | 1 083 → 1 000 | 1 772 → 2 883 |

Postgres, after the location is read beside the details and the raw data answers with its length in its first row:

- 2 000 blobs, each read by id and streamed: 3 335 → 1 974 ms.
- Opening and reading the raw data alone: 1 677 → 918 ms.
