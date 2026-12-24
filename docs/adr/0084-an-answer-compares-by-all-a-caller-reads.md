---
status: accepted
---

# An answer compares by all a caller reads

Amends [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md), guardrail 3.

## Decision

A commit compares two answers by every value their caller can read. JSON writes the values, and no longer picks them:

| What an answer holds | How it compares |
| --- | --- |
| A class or record that defines `Equals` itself | by that equality, ahead of every other row |
| A member JSON ignores, or one with a converter of its own | by the value of the member |
| An object or an app's collection of another class | as changed, whatever it holds |
| A class with a converter of its own | as changed |
| A field that no readable member shows | as changed |
| A collection or a union of an app with a field of its own | as changed |
| An object of the SDK, such as a `BigInteger` | by its `IEquatable`, else as changed; pairs and tuples by their members |
| An object derived from one of the SDK | as changed |

## Why

We do not want a branch to commit on an outdated answer. A query returned an author and the likes of their posts, the
likes marked `[JsonIgnore]`. Another branch added a liked post, and the commit passed.

## Consequences

- An answer that compares as changed makes a commit Stale once an entity its query opened was written.
- An unchanged ignored member leaves the commit Committed.
- An answer that always compares as changed gets its own `Equals` and `GetHashCode`.
- An `Equals` that compares ids alone lets every other change pass.
- An inherited `Equals` does not count, for it knows nothing of what the class adds.
- A branch keeps the values that define `Equals` until its commit, so an app leaves them as they are.
- An answer whose ignored members lead back to it compares as changed.
- A `DeterminismVerifyingMemory` lets a query pass whose answer compares as changed.
- Branches of a memory share how classes are written.
- `AnswerVerifyingWarps` compares the answers of a warp and its query in the same way. Where one always compares as
  changed, their JSON decides.

## Rejected

- Every answer with an ignored member counts as changed: such a commit goes stale for a write that changed nothing.
- Private fields compare by their values: a cache that a class fills on first use would differ.

## Measured

Release, one fingerprint of an answer whose class the memory knows, before → after.

| Answer | Time | Allocated |
| --- | --- | --- |
| A post | 2.9 → 2.2 µs | 4.3 → 3.8 KB |
| 1 000 posts | 0.55 → 0.55 ms | 1.8 → 2.3 MB |
| 1 000 results with an ignored member | 0.48 → 0.55 ms | 1.7 → 2.5 MB |
| 1 000 results with an `Equals` of their own | 0.57 → 0.61 ms | 1.7 → 1.9 MB |
