---
status: accepted
---

# Raw data arrives in parts

Amended by [ADR-0091](0091-a-browser-reaches-raw-data-by-url.md): a part has at least 5 MiB, except the last one.
Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md) and [ADR-0048](0048-a-blobs-details-are-an-entity.md).

## Decision

A blob may be saved before its raw data is there:

```csharp
new AsBlob<Video>(video, new AwaitedContent(sizeBytes, partBytes))
```

- Saving it begins an upload, kept as the entity `BlobUpload<Video>`.
- `IBlob<T>` takes the parts and names those that have arrived.
- Saving a `CompletedBlob<Video>` makes the raw data readable.
- Contents store the parts as an `IUpload`.

## Why

If the connection breaks after 3 GB, a user only sends the missing part again.

## Consequences

- The details of a replaced blob change when the upload begins, and its raw data when the upload is complete.
- `Location()` names the parts while an upload is open. So the old raw data can only be read through `Stream()`.
- Completing never copies. After a stale commit, you can complete again.
- Deleting a `BlobUpload<T>` keeps the replaced raw data. If there is none, the blob goes too.
- An upload is found by `BegunAt`, which has an index.
- A scope for the details doesn't cover `BlobUpload<T>`. So a scoped branch refuses to delete one, but a scoped memory
  lets you read it.
- `WritePart` only asks for the right to read the blob. The app decides who may upload.
- On Postgres, each part keeps a connection while it arrives.

## Rejected

- A location made from the blob's id: a stale commit would destroy the old raw data.
- Checking the size with every part: a browser may write to the storage directly.

## Format

| Contents | A part | Completing |
| --- | --- | --- |
| Ram | a stream | sets a flag |
| File | a file in `<location>.parts` | renames the folder to `<location>.complete` |
| Postgres | rows of 64 KiB in `apia_contents` | sets `is_complete` in `apia_uploads` |
| S3 | a part of a multipart upload | completes the multipart upload |
| Azure | an uncommitted block | commits the blocks |

A part only becomes visible once it is there in full.
