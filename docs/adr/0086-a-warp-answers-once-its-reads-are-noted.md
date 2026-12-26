---
status: accepted
---

# A warp answers once its reads are noted

Amends [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md): the revisions were noted after the warp had
answered.

## Decision

A branch notes the revisions of every entity a warp reads, and then runs the warp.

- A memory learns for each class of query which scopes its warp asks for. Its scoped memories share this.
- A warp that asks for a new scope runs again, once that entity is noted.

## Why

We do not want a branch to commit on an outdated count. A warp counted the posts, another branch stored one, and the
branch then noted the new revision beside the old count. The commit passed.

## Consequences

- The first query of its class in a memory runs its warp twice in a branch. Later ones run it once.
- A `ScopedMemory` made for each request learns anew each time.
- Queries that reach a warped memory through a `ScopedMemory` share what is known with all of the same result. A commit
  may ask them again without need.
- A warp that reads other entities for other terms rests on all of them, so a commit may ask it again without need.
- A branch reads all results of an aggregate's warp before it gives the first.
- A warp that asks for no scope is still not noticed.

## Rejected

- Every warp runs twice in each branch: a statement that counts would cost double each time.
- Each warp lists its entities ahead: the scopes say it already, and a list can be wrong.

## Measured

Release, macOS, Postgres, 50 000 entities. A branch counts them through a warp, saves another entity and commits. Median
milliseconds of three runs, before → after:

| Commit | Time |
| --- | --- |
| The first of a memory | 63.6–71.4 → 61.1–71.6 |
| Each later one | 29.9–31.9 → 31.0–32.2 |

Both differences stay within the spread of the runs.
