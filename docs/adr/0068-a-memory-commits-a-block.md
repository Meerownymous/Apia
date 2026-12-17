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

- We do not want to lose changes if somebody forgets the commit at the end of a use case.
- We do not want a change to get lost unnoticed if two people save at once and nobody reads the `Stale`.
- We want to read the rule of a use case at a glance.
- We want `Commit` to mean one thing, on a memory and on a branch.

## Consequences

- A block that throws writes nothing.
- The warning holds a `Commit` alone. The outcome of a use case or of a `Plant` passes unread.

## Rejected

- `using var branch = …`: leaving the block would commit, and C# hides from it whether the block threw.
- `memory.Commit(…)` that throws: the same word would answer on a branch and throw on a memory.
