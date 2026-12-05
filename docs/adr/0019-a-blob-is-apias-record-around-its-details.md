---
status: accepted
---

# A blob is Apia's record around its details

A blob type is `Blob<TDetails>`: an id, the details a use case keeps about the raw data, and the raw data
as an `IContent` that opens a stream. A composition names its blob types by their details
(`new EmptyBlobs().With<Poster>()`), and every backend takes them beside its identities.

A store keeps a blob as two parts. Its details travel as `StoredBlob<TDetails>` through the backend's
ordinary store, versioned and committed like every entity. Its raw data lies in the backend's `IContents`
under a fresh location, written in bounded chunks as the branch saves the blob. The location becomes
reachable when the details naming it commit, which makes the commit atomic outside the memory's
transaction, as [ADR-0008](0008-four-seams-one-transaction.md) allows. A commit that goes stale or fails
removes what its branch staged; a commit that goes through removes the raw data it left unnamed.

## Why

Apia builds a blob back from its stored parts on every read, binding its raw data to the backend that
holds it. With a blob type of the use case's own making, that would take reflection or a hand-written
mapping per type, and a stream member breaks the JSON a File or Postgres store writes. With `Blob<T>`,
Apia constructs the record itself and the details stay plain values every serializer carries.

## Considered Options

- A record of the use case's own carrying a stream member, mapped by a class per blob type — a second
  object to write per type, and a member no store can serialize.
- Raw data addressed by id with no details — a scope would have nothing to decide by but the id.

## Consequences

- A scope over a blob type decides by `Includes` on the details and answers `None` for its condition,
  since a blob type refuses every condition read.
- Postgres keeps raw data in `apia_contents` of the memory's schema, one row per 64 KiB part.
- Raw data a commit replaced is removed after the commit, so a reader still streaming it may find it gone
  and is told to read the blob again.
