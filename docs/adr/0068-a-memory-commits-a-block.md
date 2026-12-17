---
status: accepted
---

# A memory commits a block

## Decision

A memory runs a block on a new branch and commits it when the block ends:

```csharp
var post = await memory.CommitOrThrow(async branch => …);
```

`Commit` answers `Stale` as a value, `CommitOrThrow` throws it, and each does the same on a branch. APIA7002 warns of
a commit whose outcome nothing reads.

## Why

The use case shows its rule and its changes, and the commit is never forgotten. `Commit` means one thing wherever it
stands.

A `Stale` commit has written nothing. Until now the build passed a commit whose outcome was dropped.

## Consequences

- A block that throws writes nothing.
- The warning holds a `Commit` alone. The outcome of a use case or of a `Plant` passes unread.

## Rejected

- `using var branch = …`: leaving the block would commit, and C# hides from it whether the block threw.
- `memory.Commit(…)` that throws: the same word would answer on a branch and throw on a memory.
