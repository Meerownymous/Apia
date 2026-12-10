---
status: accepted
---

# Several tasks may use one branch at once

Several tasks may read, save and delete through one branch at once, on every backend, and commit it once they are
done: `await Task.WhenAll(ids.Select(id => branch.Entity<Post>(id)))`.

## Why

A branch noted its reads and its staged changes in plain collections. Reads at once threw
`InvalidOperationException` or lost a note, so a commit could pass over a read that had moved, and blobs saved at
once were lost. This held on Ram, File and Postgres alike.

## Consequences

- `KeyedStaging`, `KeyedStagings`, `LocationNotingContents` and `RawDataRemovingBranch` change their collections under a lock, and no lock is held across a read or a write.
- A stream of `All` or `Matching` shows the saves and the removals as they stand when it opens.
- On Ram a read through a branch takes 0,51 µs where it took 0,48. On File and Postgres the locks stay below what
  the measurement resolves.
- `ConcurrentBranchTests` holds this on every backend.

## Considered Options

- Concurrent collections — a `ConcurrentDictionary` orders entities by hash, and a commit writes them in the
  order they were saved.
