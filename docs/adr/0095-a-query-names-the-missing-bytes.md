---
status: accepted
---

# A query names the missing bytes of a blob

Amends [ADR-0091](0091-an-app-only-saves-a-blob.md).

## Decision

An app reads which bytes of a blob are still to be saved:

```csharp
await memory.Recall().Projection(
    new MissingBytesQuery<Video>(id, video, blobSizeBytes)
);
```

The answer is a list of `RawDataRange(From, LengthBytes)`. It is empty once the blob is whole.

## Why

After a page is loaded again, an app only sends the rest of 3 GB.

## Consequences

- The query takes the same id, details and size as the pieces. Pieces of another file don't count.
- `EntityScopes` also cover the pieces of a blob. Who may not read the details gets every byte as missing, as if nothing
  was saved.
- If all pieces are stored but a crash kept Apia from joining them, the query names the last one. Saving it again joins
  them.
- An empty blob that was never saved misses a range of 0 bytes.

## Rejected

- Only the id: pieces of two files would count together.
- A member of `IBlob<T>`: a whole blob has no missing bytes, and an incomplete one is not found.
- A mark of the file in `PartialContent`: every app would have to pass one, even if its files are never replaced.
- Indexing the fingerprint of the details: a blob has few pieces, and the index on its id finds them.
