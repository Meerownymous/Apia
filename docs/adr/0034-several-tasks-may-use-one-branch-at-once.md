---
status: accepted
---

# Several tasks may use one branch at once

## Decision

Several tasks may read, save and delete through one branch at once, on every backend. They commit it once they are all
done.

```csharp
await Task.WhenAll(ids.Select(id => branch.Entities<Post>().Entity(id)));
```

## Why

A branch noted its reads and its staged changes in plain collections. Parallel reads threw `InvalidOperationException`
or lost a note, so a commit could miss a read that had moved. Blobs that were saved in parallel got lost. This happened
on Ram, File and Postgres.

## Consequences

- `KeyedStaging`, `KeyedStagings`, `LocationNotingContents` and `RawDataRemovingBranch` change their collections under a
  lock. No lock is held during a read or a write.
- A stream of `All` or `Matching` shows the saves and the removals as they are when it opens.
- On Ram, a read through a branch takes 0,51 µs, up from 0,48. On File and Postgres, the locks cost too little to
  measure.
- `ConcurrentBranchTests` checks this on every backend.

## Rejected

- Concurrent collections: a `ConcurrentDictionary` orders entities by hash, but a commit writes them in the order they
  were saved.
