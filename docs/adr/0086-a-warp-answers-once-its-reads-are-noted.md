---
status: accepted
---

# A warp runs after its reads are noted

Amends [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md): before, the revisions were noted after the warp
had answered.

## Decision

A branch first notes the revisions of every entity that a warp reads, and then runs the warp.

- For each class of query, a memory learns which scopes its warp asks for. Its scoped memories share this.
- If a warp asks for a new scope, that entity is noted and the warp runs again.

## Why

A branch could commit on an outdated count. A warp counted the posts, and another branch stored one. The first branch
then noted the new revision together with the old count, and the commit passed.

## Consequences

- In a branch, the first query of its class in a memory runs its warp twice. Later ones run it once.
- A `ScopedMemory` created for each request learns again each time.
- Queries that reach a warped memory through a `ScopedMemory` share what is known if they have the same result type. A
  commit may ask them again unnecessarily.
- If a warp reads different entities for different terms, it depends on all of them. A commit may ask it again
  unnecessarily.
- A branch reads all results of an aggregate's warp before it returns the first.
- A warp that asks for no scope still goes unnoticed.

## Rejected

- Every warp runs twice in each branch: a statement that counts would cost double each time.
- Each warp lists its entities in advance: the scopes already say it, and a list can be wrong.

## Measured

Release, macOS, Postgres, 50 000 entities. A branch counts them through a warp, saves another entity and commits. Median
milliseconds of three runs, before → after:

| Commit | Time |
| --- | --- |
| The first of a memory | 63.6–71.4 → 61.1–71.6 |
| Each later one | 29.9–31.9 → 31.0–32.2 |

Both differences are within the spread of the runs.
