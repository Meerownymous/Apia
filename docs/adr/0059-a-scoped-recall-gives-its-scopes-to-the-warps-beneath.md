---
status: accepted
---

# A scoped recall gives its scopes to the warps beneath it

Amended by [ADR-0081](0081-a-scope-says-how-far-it-narrows.md): a scope answers `AllIncluded` and `NoneIncluded` instead
of a constant.
Amends [ADR-0051](0051-a-memory-scopes-itself-and-takes-its-warps-along.md).

## Decision

`ScopedRecall` wraps an aggregate query in `ScopedAggregateQuery` and a projection in `ScopedProjectionQuery`. Each
answers by itself within the scopes. It passes a warp on through `ScopedWarps`, so the warp also answers within the
scopes.

```csharp
new AsMemory(
    memory.Recall(),
    new AsMemorizing(branch)
).Scoped(scopes)
```

Here, a warp of `memory` answers within `scopes`. The same is true behind a `ScopedBranch`.

If two scopings cover one entity, the warp gets one scope that includes only what both include. It has both conditions.
A condition of true or false stays a constant, so a warp can still take its shortcut.

## Why

A scoped recall wrapped each query in one without terms. A warp beneath it found nothing to answer, so a use case on a
branch lost every warp.

A memory scoped twice gave its warps the scope of only one scoping. They read posts that the other one excludes.

## Consequences

- A warp runs within every scope above it.
- If a scope has no condition, the warp reads nothing of the entity, and the query answers by itself.
- A warp of an inner memory also answers beneath an outer `WarpedMemory` or `ScopedMemory`, before the outer warps.
- `RecallDecoratingAggregateQuery` and `RecallDecoratingProjectionQuery` stay for `BlobRecall`, which is beneath the
  warps.

## Rejected

- **`Scoped` as a member of `IRecall`.** Every recall would have to scope itself, and the interface would grow.
- **A scope that throws if it has no condition.** A use case would fail although the query can answer.

## Measured

Operations a second at 5 000 posts, one at a time, Release, Postgres 16 in Docker on macOS, one run each. The scope is
one author's posts. The warps read the whole memory, so they are no faster than the query.

| Case | RAM | File | Postgres |
| --- | --- | --- | --- |
| Point reads within a scope | 500 000 → 666 667 | 19 608 → 20 408 | 3 929 → 4 158 |
| A count through its warp within a scope | 2 703 → 2 703 | 67 → 73 | 243 → 258 |
| All posts through the warp, memory built from a branch | 3 125 → 2 703 | 90 → 92 | 182 → 180 |
| All posts through the warp, scoped twice | 2 326 → 1 887 | 90 → 90 | 168 → 164 |
| Commits of one post within a scope | 100 000 → 100 000 | 244 → 242 | 1 136 → 1 124 |

The arrow goes from fdc04e5e to this change. We timed RAM in whole milliseconds, so its spread is noise. A memory scoped
twice now joins both conditions, which makes RAM a fifth slower.
