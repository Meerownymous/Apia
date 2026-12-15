---
status: accepted
---

# A blob streams its own raw data

Amended by [ADR-0048](0048-a-blobs-details-are-an-entity.md): the head is split into the details, stored as an
entity of their own, and the location of the raw data.

A blob type is `AsBlob<TDetails>`, an object behind `IBlob<TDetails>`: it answers the details a use case keeps about
the raw data, stored under their id, and it opens its raw data as a stream. A composition gives the blueprint of
the details a `BlobFeature` ([ADR-0033](0033-a-memory-is-composed-of-blueprints.md)):

```csharp
new FileMemory(
    "data",
    new EntityBlueprint<Poster>(
        poster => poster.PosterId,
        new BlobFeature(new FileContents("posters"))
    )
)
```

A store keeps a blob as two parts. Its head, `BlobHead<TDetails>`, holds the id, the details and the
location of the raw data, and travels through the backend's ordinary store, versioned and committed like
every entity. Its raw data lies in the `IContents` the composition gives, under that location, written in
bounded chunks as the branch saves the blob. The location becomes reachable when the head naming it commits,
which makes the commit atomic outside the memory's transaction, as
[ADR-0008](0008-four-seams-one-transaction.md) allows. A commit that goes stale or fails removes what its branch staged; a commit that goes through
removes the raw data it left unnamed.

`BlobMemory<TDetails>` keeps the blobs. It saves a blob's head as an entity of the memory it wraps and hands
every other entity on, so stores, branches and stagings know entities alone.

## Why

The raw data belongs to the blob, so the blob streams it: a use case asks `blob.Stream()` and holds one
object. A serializer carries values only, so the head is a record of values, and Apia builds the blob from
the head and the backend's contents on every read. With a blob type of the use case's own making, that
would take reflection or a hand-written mapping per type; with `Blob<T>`, Apia constructs the object
itself and the details stay plain values every serializer carries.

## Considered Options

- `Blob<T>` as a record carrying an `IContent` — a record that holds behaviour, which the design rules keep
  to classes.
- A record of the use case's own carrying a stream member, mapped by a class per blob type — a second
  object to write per type, and a member no store can serialize.
- Blobs kept by the stores of every backend — the blob types and the contents travel through every branch and
  staging, each of which hands them on, and a Stale outcome on Postgres names the head in place of the blob.
- A `BlobMemory` the caller lays around the memory — it takes the warps and the identity of the head a second
  time, and one wrapping per blob type.
- The replaced blob looked up in the committed state as the commit begins — commits that replace one blob at once
  all go through, and each leaves the raw data of the one before in the contents: 308 of 320 on Postgres.
- Raw data addressed by id with no details — a scope would have nothing to decide by but the id.

## Consequences

- A scope over a blob type decides by `Includes` on the details and answers `None` for its condition,
  since a blob type refuses every condition read.
- Postgres keeps raw data in `apia_contents` of the memory's schema, one row per 64 KiB part.
- A stored blob streams its raw data with its length known and seeks to any offset on every backend, so a web
  application answers range requests. On Postgres a seek reads again from the part its offset lies in.
- Raw data a commit replaced is removed after the commit, so a reader still streaming it may find it gone
  and is told to read the blob again.
- Saving or deleting a blob reads the blob it replaces through its branch, so the commit protects that read as
  it protects every read by id. Of commits that replace one blob at once, one goes through and the others answer
  Stale and remove what they wrote, so no raw data is left behind.
- Raw data is written while the replaced blob is read. A branch's first read goes ahead alone: on a new database
  it lays out the schema, which Marten and the contents would otherwise create at the same time.
- The file backend writes raw data under 80 KiB through to the drive, and the flush of the commit empties the
  drive's cache for all of it: 1000 blobs of 4 KiB take 0.14 s on macOS, where a flush for each took 4 s. This
  holds where the raw data lies on the drive the memory commits to. Elsewhere on macOS a power failure may take
  raw data the drive still caches.
- A commit that throws may have gone through, so the branch reads what the blobs name by then and removes the
  rest; where it cannot read them, all of it stays.
- Contents that fail to remove raw data leave it behind, and the commit's outcome stands.

Amended by [ADR-0047](0047-a-type-argument-is-an-interface-or-a-record.md): a blob is saved, read and scoped as `IBlob<TDetails>`.
