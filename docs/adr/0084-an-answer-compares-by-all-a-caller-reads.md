---
status: accepted
---

# Answers are compared by everything a caller can read

Amends [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md), guardrail 3.

## Decision

A commit compares two answers by every value that their caller can read. JSON still writes the values, but it no longer
decides which ones count:

| What an answer contains | How it is compared |
| --- | --- |
| A class or record that defines `Equals` itself | by that `Equals`, before any other row applies |
| A member that JSON ignores, or one with its own converter | by the value of the member |
| An object or an app's collection whose class is now a different one | as changed, whatever it contains |
| A class with its own converter | as changed |
| A field that no readable member shows | as changed |
| An app's collection or union that has its own field | as changed |
| An object of the SDK, such as a `BigInteger` | by its `IEquatable`, or as changed if it has none; pairs and tuples by their members |
| An object derived from one of the SDK | as changed |

## Why

A branch could commit on an outdated answer. A query returned an author and, marked `[JsonIgnore]`, the likes of their
posts. Another branch added a liked post, and the commit passed.

## Consequences

- If an answer counts as changed, the commit is Stale once an entity that its query opened was written.
- If an ignored member hasn't changed, the commit is Committed.
- Give an answer that always counts as changed its own `Equals` and `GetHashCode`.
- An `Equals` that only compares ids misses every other change.
- An inherited `Equals` does not count, because it doesn't know what the class adds.
- A branch keeps the values that define `Equals` until its commit, so an app must not change them.
- An answer counts as changed if its ignored members lead back to it.
- A `DeterminismVerifyingMemory` accepts a query whose answer counts as changed.
- A memory learns once which values a class shows.
- `AnswerVerifyingWarps` compares the answers of a warp and its query in the same way. If one always counts as changed,
  JSON decides.

## Rejected

- Treating every answer with an ignored member as changed: a write that changes nothing in it would still make the
  commit stale.
- Comparing private fields by their values: a cache that a class fills on first use would differ.

## Measured

Release, one fingerprint of an answer whose class the memory already knows, before → after.

| Answer | Time | Allocated |
| --- | --- | --- |
| A post | 2.9 → 2.2 µs | 4.3 → 3.8 KB |
| 1 000 posts | 0.55 → 0.55 ms | 1.8 → 2.3 MB |
| 1 000 results with an ignored member | 0.48 → 0.55 ms | 1.7 → 2.5 MB |
| 1 000 results with an `Equals` of their own | 0.57 → 0.61 ms | 1.7 → 1.9 MB |
