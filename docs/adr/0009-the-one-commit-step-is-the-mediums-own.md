---
status: accepted
---

# The one commit step is the medium's own

Amended by [ADR-0056](0056-a-ram-read-goes-on-in-the-state-it-began-with.md): a Ram read takes no turn.

Amended by [ADR-0012](0012-a-read-waits-for-a-publication.md): a File read waits for a publication alone.

## Decision

A commit compares and writes in one step. The backend makes that step indivisible.

| Backend | How |
| --- | --- |
| Ram, File | The commits of a memory take turns. A commit holds its turn across comparison and write. |
| Postgres | A commit compares and writes in a serializable transaction of its own. The database refuses one of two commits it cannot order. The branch's reads are then asked again to find the moved one ([ADR-0010](0010-a-refusal-is-asked-about.md)). A read through a branch holds nothing open. |

For [ADR-0005](0005-every-backend-behaves-the-same.md), Ram and File also give:

| Backend | What |
| --- | --- |
| Ram, File | A read takes the turn, so it sees a whole commit or none of it (`CommitVisibilityTests`). |
| File | A turn belongs to the directory. Memories and processes over one directory take turns. A process that dies leaves no turn behind. |
| File | All entities are published as one. An interrupted publication is finished before the next read. |

This amends guardrail 7 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md): reads by id are
checked inside the step.

## Why

Guardrail 1 of ADR-0004 asks for one atomic step.

## Consequences

- Racing commits end as one commit and one Stale on every backend (`RacingCommitTests`).
- Ram and File commits wait for each other, whatever they touch. File reads wait for a publication alone
  ([ADR-0012](0012-a-read-waits-for-a-publication.md)).
- On Ram a read of all entities of one kind holds the turn while it copies (#75).
- The connection pool bounds Postgres commits
  ([ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)).

## Rejected

- Conditional writes per entity through Marten's expected version: Marten applies it per kind of document, and a
  blind write has no version.
- Advisory locks per entity id: commits that compete for nothing would wait.
- A serializable session per branch: it holds a transaction for the branch's life.

## Measured

Ram, a commit beside a reader of all entities of one kind:

- 0,33–0,38× its idle rate.
- One commit waits 2,66 / 3,33 / 49,93 ms over 5 000 / 50 000 / 200 000 entities.
