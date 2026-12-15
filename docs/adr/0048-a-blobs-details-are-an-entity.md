---
status: accepted
---

# A blob's details are an entity

Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md). A store keeps a blob as two entities of the same id:

- its **details**, stored as themselves, read with `Entity<Poster>`, searched with `Matching<Poster>` and scoped by an
  `IScope<Poster>` that states its condition;
- its **location**, `BlobLocation<T>(Id, Location, DetailsFingerprint)`, naming where the raw data lies and the
  fingerprint of the details it belongs to, the hash of their JSON (`JsonIdentity<T>`).

A branch writes both in one commit, so a blob stays atomic as ADR-0025 states. Raw data still lies under a location of
its own, which the committed location reaches.

A blob is read as `IBlob<T>`. A read by id fetches the details and the location side by side; a read of all blobs
fetches the details, and `Stream()` the location of each. A location saved with
other details than the blob holds throws `InvalidOperationException` naming "Read the blob again"; one saved with the
same details streams its raw data.

Details saved by themselves replace those of their blob and keep its raw data; details without a blob throw
`InvalidOperationException`. Details deleted by themselves delete their blob and its raw data.

A scope over the details holds for their blobs: `ScopesWith` answers an `IBlob<T>` with a `BlobScope` deciding by the
details, where no rule of its own for those blobs stands. Several blobs hang on one entity through details that name
it: `Recording(RecordingId, ConcertId, …)`, read with `Matching<Recording>(each => each.ConcertId == concert)`.

## Why

A scope over a blob had nothing to state its condition with: `blob.Details()` is a call, and the condition language
reads members alone (ADR-0016). A warp handed the scopes could not hold a blob to them. Stored as themselves, the details
carry a condition like every entity.

## What was measured

2 000 blobs of 1 KiB, before and after, in ms:

| Backend | Commit | Details read | Read and streamed |
|---|---|---|---|
| Ram | 28 → 32 | 3 → 3 | 4 → 14 |
| File | 412 → 440 | 301 → 308 | 390 → 676 |
| Postgres | 2 044 → 2 230 | 1 083 → 1 000 | 1 772 → 2 883 |

A read for the details costs what it cost; opening the raw data costs one read of the location more.

A streamed read by id on Postgres then took three round trips one after another: the details, the location, and the
length of the raw data ahead of its bytes. The location is now read beside the details, and the raw data answers with
its length in its first row. 2 000 blobs of 1 KiB, each read by id and streamed: 3 335 → 1 974 ms; opening and reading
the raw data alone: 1 677 → 918 ms.

## Consequences

- On Postgres the details are a Marten document: their identity names a member, as ADR-0027 asks of every entity, and a
  document store of your own maps them.
- A commit names details and location of a blob as one changed `IBlob<T>`.
- `Matching<IBlob<T>>` throws; the details are searched with `Matching<T>`.

## Considered Options

- The location derived from the blob's id — a save overwrites the raw data before its commit decides, so a stale commit
  destroys what stood committed.
- The location read with the details — every read pays for it, listing and searching included.
- The condition over the blob rewritten onto the head — an expression visitor in place of composed objects.
- A blob naming the entities it belongs to — visibility becomes a join, and the list is kept by hand.
