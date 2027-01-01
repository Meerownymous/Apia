---
status: accepted
---

# A memory runs a block and commits it

Amended by [ADR-0097](0097-an-expected-outcome-is-a-value.md): `CommitOr` replaces `CommitOrThrow`.

## Decision

A memory runs a block on a new branch and commits the branch when the block ends:

```csharp
var post = await memory.CommitOrThrow(async branch => …);
```

`Commit` returns `Stale` as a value, and `CommitOrThrow` throws it. Both do the same on a branch. APIA7002_UnreadCommit warns
about a commit if nothing reads its outcome.

## Why

- If somebody forgets the commit at the end of a use case, its changes would be lost.
- If two people save at once and nobody reads the `Stale`, one change would get lost unnoticed.
- We want to see the rule of a use case at a glance.
- We want `Commit` to mean the same thing on a memory and on a branch.

## Consequences

- If a block throws, nothing is written.
- The warning only covers a `Commit`. It doesn't report an unread outcome of a use case or of a `Plant`.

## Rejected

- `using var branch = …`: leaving the block would commit, and C# doesn't tell the branch whether the block threw.
- `memory.Commit(…)` that throws: the same word would return an outcome on a branch and throw on a memory.
