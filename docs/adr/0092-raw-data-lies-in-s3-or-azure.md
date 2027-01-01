---
status: accepted
---

# Raw data lies in S3 or Azure

Amends [ADR-0083](0083-a-memory-brings-the-contents-of-its-blobs.md).
Amended by [ADR-0096](0096-a-browser-sends-raw-data-to-the-storage.md): a browser can send and load raw data directly.

## Decision

The packages `Apia.S3` and `Apia.Azure` each have a class for the contents of a `BlobFeature`:

```csharp
new EntityBlueprint<Video>(video => video.VideoId)
    .WithBlobs(new S3Contents(client, "videos"))
```

The bytes pass through the app. The app only saves, reads and deletes
([ADR-0091](0091-an-app-only-saves-a-blob.md)), so it works with every contents.

## Why

Large raw data is cheap to keep there, and any number of servers reach it.

## Consequences

- The app creates the client and the bucket or container. So it also decides on keys, regions and retries.
- The details stay in the memory. A backup of the one without the other loses blobs.
- S3 wants the length of a request first. So `S3Contents` holds 5 MiB in memory for each blob it writes, and more after
  5 GB.
- If a server dies while it writes, its raw data stays in the storage without a blob. In S3, a lifecycle rule for
  incomplete multipart uploads removes the part that was sent.
- `AzureContents` sends blocks of 4 MiB. Azure drops blocks of a write that broke off after a week.

## Rejected

- One package for both: an app would load the client of the storage it doesn't use.
- Creating the bucket: the app may lack the right, and a typing error would create a second one.
- URLs for a browser in the same classes: that is a choice of its own, and is made in [ADR-0096](0096-a-browser-sends-raw-data-to-the-storage.md).

## Format

One object or block blob for each location, named after the location as 32 hex digits.
