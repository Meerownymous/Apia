---
status: accepted
---

# A query is observed, and a warp names its types

A query names no entity types. `TypeObservingRecall` records every type a query opens while it answers
itself, and the branch keeps them with the answer for [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md)'s
fast path and lock set. A query asked inside another is part of its answer, so its types count for the
outer question.

An override is now called a warp: it reaches the same answer by a shorter way. A warp reads past the
vaults, so it names the types its own statement reads; what it reads through its recall is recorded.
ADR-0006's choice whether a projection warp answers inside a scope arises only where a warp exists, and
that warp has named its types.

`VerifiedWarps` is a decorator for an application's tests: it answers every warped question by the
query's own implementation as well, and fails when the answers differ or the query opened a type the
warp leaves out.

## Why

A list on every query restates what its implementation already says, and keeping the two in step was
the author's work on every query. The record is sound for reads that depend on the data: a feed that
finds no user reads no posts, so only a write of a user can change its answer.

## Consequences

- `IAggregateQuery` and `IProjectionQuery` lose `ReadTypes`; the warp interfaces gain it.
- `TypeObservingRecall` replaces `DeclaredRecall`.
- `VerifiedWarps` checks a warp only on the data a test reaches.
- How many queries an application warps is open while Apia has no users. Should it be many, a generator
  can write a warp's list from its query's syntax, and the interfaces stay as they are.

## Considered Options

- Every query names its types (ADR-0006) — the memory can find them itself.
- A source generator reads the types at compile time — a query handing its recall to a smaller object is
  invisible to it, every query must be partial, and the library carries a generator project.
- Backends hand a warp its storage one type at a time — SQL in a string reaches past any such door.
- Name "Boost" — in search engines a boost reorders results. "Speedup" is a ratio.
- No types at all — every commit asks every question again and locks every type.
