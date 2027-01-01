---
status: accepted
---

# An app only saves a blob, also in pieces

Amended by [ADR-0095](0095-a-query-names-the-missing-bytes.md).
Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md) and [ADR-0048](0048-a-blobs-details-are-an-entity.md).

## Decision

An app only saves, reads and deletes. The app saves each piece:

```csharp
await branch.SaveBlob(video, new PartialContent(raw, from, blobSizeBytes));
```

With every byte there, it is readable.

## Why

If the connection breaks after 3 GB, a user only resends one piece.

## Consequences

- Pieces belong together by blob id, details and size. Where they overlap, their bytes must be equal.
  An app that replaces files adds a mark of the file to the details, such as a hash.
- Pieces come in any order, at once and to different servers. If one comes twice, the later one counts.
- Until the last piece is there, a replaced blob stays as it was. A new one is not found, and
  `Blobs<Video>().EntityOr(id, missing, incomplete)` tells the two apart.
- Reading pieces fails if the blob is replaced meanwhile.
- A scope checks each piece, and the first piece says whose an incomplete blob is. Other details that
  come in during the commit stay, and the pieces wait. Sending the last one again joins them, or throws
  `UnauthorizedAccessException` for another owner.
- A piece repeated after the last waits for a next blob.
- A piece older than seven days goes when another blob is whole.

## Rejected

- An upload that the app begins, writes to and completes: the app had to know its state.
- Pieces noted in the location of the blob: pieces at the same time would make each other stale.
- Copying the pieces together: a blob of 3 GB would be written twice.

## Format

Each piece is raw data at its own location and an entity `BlobPiece<T>`, with an index on `BlobId` and one on
`ArrivedAt`. The branch that finds all bytes after its commit writes the `BlobLocation<T>` with every piece, and deletes
the entities.
