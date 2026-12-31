---
status: accepted
---

# A browser reaches raw data by URL

Amends [ADR-0090](0090-raw-data-arrives-in-parts.md).

## Decision

`Apia.S3` and `Apia.Azure` are packages of their own. Each has contents for a `BlobFeature`, and `IBlobUrls`:

```csharp
var urls = new S3Urls(client, "videos", TimeSpan.FromMinutes(15));
await urls.UploadUrl(blob, 0);
await urls.DownloadUrl(blob);
```

A URL is made from an `IBlob<T>`, so whoever may not read the blob gets none.

## Why

If the raw data doesn't pass through our server, the server needs no bandwidth for it.

## Consequences

- The storage lists the parts that arrived. A part of the wrong size doesn't count.
- S3 refuses small parts and more than 10,000 of them. So every contents asks for parts of at least 5 MiB, except the
  last one.
- Making a URL asks the storage once, because an upload may have ended.
- If a part is sent again with another size while the upload is completed, completing throws.
- While a blob is being replaced, its old raw data has no URL.
- `AzureUrls` needs the key of the account. An Azure URL for a part can overwrite the whole blob until it expires.
- A server passes a part on through its URL too, unbuffered.
- Without the permission `s3:ListBucket`, S3 refuses to say that raw data is missing, and an upload fails.
- Writing raw data in one go to S3 buffers 5 MiB, and more after 1,000 parts.

## Rejected

- Keeping the upload id of S3 in `BlobUpload<T>`: every other contents would carry it too.
- URLs as a member of `IBlob<T>`: most contents have none.

## Measured

1,000 uploads of 100 KB at once through URLs, with beginning and completing, on local emulators:

| Storage | Seconds |
| --- | --- |
| S3 (MinIO) | 12 |
| Azure (Azurite) | 11 |
