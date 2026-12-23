---
status: accepted
---

# An answer compares by all a caller reads

Amends [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md), guardrail 3.

## Decision

A commit compares two answers by every value their caller can read. JSON writes the values, and no longer picks them:

| What an answer holds | How it compares |
| --- | --- |
| A member JSON ignores, or one with a converter of its own | by the value of the member |
| A class with a converter of its own | as changed |
| A field that no readable member shows | as changed |
| A collection of an app with a field of its own | as changed |

## Why

We do not want a branch to commit on an outdated answer. A query returned an author and the likes of their posts, the
likes marked `[JsonIgnore]`. Another branch added a liked post, and the commit passed.

## Consequences

- An answer that compares as changed makes a commit Stale once an entity its query opened was written.
- An unchanged ignored member leaves the commit Committed.
- An answer whose ignored members lead back to it compares as changed.
- A `DeterminismVerifyingMemory` lets a query pass whose answer compares as changed.

## Rejected

- Every answer with an ignored member counts as changed: such a commit goes stale for a write that changed nothing.
- Private fields compare by their values: a cache that a class fills on first use would differ.

## Measured

Release, one fingerprint of an answer, before → after.

| Answer | Time | Allocated |
| --- | --- | --- |
| A post | 3.0 → 6.8 µs | 4.5 → 8.3 KB |
| 1 000 posts | 1.7 → 1.5 ms | 1.9 → 2.0 MB |
| 1 000 results with an ignored member | 0.5 → 0.8 ms | 1.7 → 2.6 MB |
