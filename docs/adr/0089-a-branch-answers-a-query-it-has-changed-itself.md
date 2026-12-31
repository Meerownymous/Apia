---
status: accepted
---

# A branch answers a query without its warp if it has changed the entities

Amends [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md) and
[ADR-0082](0082-a-count-needs-no-warp-of-its-own.md).

## Decision

If a branch has saved or deleted an entity that a warp reads, the query answers itself. In every other case, the warp
answers.

- A memory already knows which entities the warp of each query reads: those it asks a scope for
  ([ADR-0086](0086-a-warp-answers-once-its-reads-are-noted.md)).
- A change to a blob also counts as a change to its details, and the other way round.
- A branch counts through `PostgresCountWarp` too. It counts where the branch commits, so a replica is not asked.

## Why

A warp in SQL can't see what its branch has staged. If a use case saved a booking and then counted the
bookings through a warp, its own booking was missing.

## Consequences

- After a change, a query over that entity costs as much as it does without its warp.
- A commit that asks a question again uses the warp exactly if the first answer did.
- Queries that reach a warped memory through a `ScopedMemory` share what is known. One of them may answer itself
  although nothing it reads has changed.
- A warp that asks for no scope still misses staged changes. `AnswerVerifyingWarps` finds it in a test.

## Rejected

- Writing the staged changes into the database before the warp runs: other branches would wait for the open transaction.
- Handing the staged changes to the warp: every author would have to merge them in SQL.
