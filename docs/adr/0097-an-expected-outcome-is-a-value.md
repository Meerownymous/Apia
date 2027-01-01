---
status: accepted
---

# An expected outcome is a value

Amends [ADR-0068](0068-a-memory-commits-a-block.md).

## Decision

An expected outcome that the code can't settle itself is a value in the return type, up to the edge of the app. The edge
answers it, as an endpoint makes a status of it. The caller names the answer where they ask:

```csharp
await branch.CommitOr(new Conflict("The post changed."));
await posts.EntityOr(postId, new NoSuchPost(postId));
```

An exception only reports what the caller can't expect, such as a lost connection or a broken promise of the code.
`CommitOrThrow` and `EntityOrThrow` are gone.

## Why

- Each path the code can take is modelled, and the compiler asks for every one.
- The signature of a method shows every outcome.
- An exception for a `Stale` ends as an error of the server, although trying again helps.

## Consequences

- APIA7002_UnreadCommit also warns if nothing reads the outcome of a `CommitOr`.
- A test writes `AssertBranch.Commits` or `AssertMemory.Finds`, which fail with the names of what changed or is missing.
- `RawDataLocationQuery` answers with the location, `NotFound`, `IncompleteBlob` or `NoSingleLocation`.
- A new blob whose pieces are not all there is `NotFound`, or the second answer of `EntityOr`.
- A use case with several refusals still checks for `Stale` itself.

## Rejected

- Both ways side by side: the shorter one, which throws, would hide the outcome.
- An answer made by a function of the `Stale`: `Commit` and `Match` already do that.
