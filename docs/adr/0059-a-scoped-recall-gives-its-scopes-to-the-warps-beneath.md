---
status: accepted
---

# A scoped recall gives its scopes to the warps beneath

Amends [ADR-0051](0051-a-memory-scopes-itself-and-takes-its-warps-along.md): a memory built from a running branch
answers through the warps of the memory too.

## Decision

`ScopedRecall` wraps an aggregate query in `ScopedAggregateQuery` and a projection in `ScopedProjectionQuery`. Each
answers by itself within the scopes. It passes a warp on through `ScopedWarps`, so the warp answers within the scopes
as well.

```csharp
new AsMemory(
    memory.Recall(),
    new AsMemorizing(branch)
).Scoped(scopes)
```

A warp of `memory` answers within `scopes` here, and so it does behind a `ScopedBranch`.

Where two scopings cover one entity, the warp gets one scope that includes what both include. It has both conditions.

## Why

A scoped recall wrapped each query in one without terms. A warp beneath it found nothing to answer, so a use case on a
branch lost every warp.

A memory scoped twice gave its warps the scope of one scoping alone. They read posts that the other scoping excludes.

## Consequences

- A warp runs within every scope above it.
- Where a scope has no condition, the warp reads nothing of the entity, and the query answers by itself.
- A warp of an inner memory answers beneath an outer `WarpedMemory` or `ScopedMemory`, ahead of the outer warps.
- `RecallDecoratingAggregateQuery` and `RecallDecoratingProjectionQuery` stay for `BlobRecall`, which is beneath the
  warps.

## Rejected

- **`Scoped` as a member of `IRecall`.** Every recall would scope itself, and the interface would grow.
- **The fallback of `ScopedWarps` written again in the two queries.** It would be in three places.
- **A scope that throws where it has no condition.** A use case would fail where the query answers well.
