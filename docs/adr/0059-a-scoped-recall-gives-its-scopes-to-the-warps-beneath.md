---
status: accepted
---

# A scoped recall gives its scopes to the warps beneath

Amended by [ADR-0081](0081-a-scope-says-how-far-it-narrows.md): a scope
answers `AllIncluded` and `NoneIncluded` in place of a constant.
Amends [ADR-0051](0051-a-memory-scopes-itself-and-takes-its-warps-along.md).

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

Where two scopings cover one entity, the warp gets one scope that includes what both include. It has both conditions,
and a condition of true or false stays a constant, so a warp still takes its shortcut.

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
- **A scope that throws where it has no condition.** A use case would fail where the query answers well.

## Measured

Operations a second at 5 000 posts, one at work, Release, Postgres 16 in Docker on macOS, one run each. The scope is
one author's posts. The warps read the whole memory, so they answer no faster than the query.

| Case | RAM | File | Postgres |
| --- | --- | --- | --- |
| Point reads within a scope | 500 000 → 666 667 | 19 608 → 20 408 | 3 929 → 4 158 |
| A count through its warp within a scope | 2 703 → 2 703 | 67 → 73 | 243 → 258 |
| All posts through the warp, memory built from a branch | 3 125 → 2 703 | 90 → 92 | 182 → 180 |
| All posts through the warp, scoped twice | 2 326 → 1 887 | 90 → 90 | 168 → 164 |
| Commits of one post within a scope | 100 000 → 100 000 | 244 → 242 | 1 136 → 1 124 |

The arrow leads from fdc04e5e to this change. RAM counts in whole milliseconds, so its spread is noise. A memory scoped
twice now joins both conditions, which costs RAM a fifth.
