---
status: accepted
---

# An app only saves a blob, also in pieces

## Decision

An app only saves, reads and deletes. It saves each piece, and can ask which bytes are missing:

```csharp
await branch.SaveBlob(video, new PartialContent(raw, from, blobSizeBytes));

await memory.Recall().Projection(
    new MissingBytesQuery<Video>(id, video, blobSizeBytes)
);
```

With every byte there, the blob is readable.

## Why

If the connection breaks after 3 GB, a user only resends one piece.

## Consequences

- Pieces belong together by blob id, details and size. An app that replaces files adds a mark of the file to the
  details, such as a hash.
- Pieces come in any order, at once and to different servers. If one comes twice, the later one counts.
- Until the last piece is there, a replaced blob stays as it was. A new one is not found, and
  `Blobs<Video>().EntityOr(id, missing, incomplete)` tells the two apart.
- A scope checks each piece. Who may not read the details gets every byte as missing.
- If the details change during the commit, or the app crashes then, the pieces wait. Sending the last one again joins
  them.
- A piece older than seven days goes when another blob is whole.

## Rejected

- An upload that the app begins, writes to and completes: the app had to know its state.
- Pieces noted in the location of the blob: pieces at the same time would make each other stale.
- Copying the pieces together: a blob of 3 GB would be written twice.
- Missing bytes by id only: pieces of two files would count together.

## Format

Each piece is raw data at its own location and an entity `BlobPiece<T>`, with an index on `BlobId` and one on
`ArrivedAt`. The branch that finds all bytes after its commit writes the `BlobLocation<T>` with every piece, and deletes
the entities.
