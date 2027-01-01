---
status: accepted
---

# A browser sends raw data to the storage

Amends [ADR-0092](0092-raw-data-lies-in-s3-or-azure.md).

## Decision

`S3Transfer` and `AzureTransfer` give a browser URLs. The app asks for what the browser sent, and saves it as the
content of a blob:

```csharp
var content = await direct.SentContent(place.Id);
```

The answer is the content or `NoSuchFile`. `IContent` and `IBlob<T>` get the method `WriteTo(contents, location)`. By
default it writes the stream. Sent content lets the storage copy the file instead.

## Why

The bytes don't pass through the server. Saving stays the only way to a blob, so scopes, stale commits and the cleanup
work as before.

## Consequences

- The copy has a new location. Whoever still has the old URL can't change the blob.
- The sent file stays, so a use case can save it again after a stale commit. A later save removes files whose URL
  expired more than a day ago.
- After the copy, Apia opens it through the contents. If it isn't there, the contents are another storage, and the
  bytes pass through the app.
- `RawDataLocationQuery` names the location, and scopes decide who may ask. It gives the same answer each time. A URL
  changes with the time, so it is no query.
- `SentContent` asks the storage once. A file that vanishes before the save throws. S3 answers 403 for a
  missing file if the app lacks `s3:ListBucket`.
- A file has at most about 5 GB.

## Rejected

- Contents that know URLs: every backend would have to answer for something only two can do.
- Moving the sent file: a stale commit would lose it.
