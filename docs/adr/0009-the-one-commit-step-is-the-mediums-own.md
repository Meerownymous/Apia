---
status: accepted
---

# Each backend makes a commit atomic in its own way

Amended by [ADR-0056](0056-a-ram-read-goes-on-in-the-state-it-began-with.md): a Ram read takes no turn.

Amended by [ADR-0012](0012-a-read-waits-for-a-publication.md): a File read only waits for a publication.

## Decision

A commit compares and writes in one step. The backend makes sure that nothing can come in between.

| Backend | How |
| --- | --- |
| Ram, File | The commits of a memory take turns. A commit keeps its turn while it compares and writes. |
| Postgres | A commit compares and writes in its own serializable transaction. If the database can't put two commits in order, it refuses one of them. Apia then checks the branch's reads again to find the one that changed ([ADR-0010](0010-a-refusal-is-asked-about.md)). A read through a branch keeps nothing open. |

Because of [ADR-0005](0005-every-backend-behaves-the-same.md), Ram and File also guarantee:

| Backend | What |
| --- | --- |
| Ram, File | A read takes the turn, so it sees a whole commit or none of it (`CommitVisibilityTests`). |
| File | A turn belongs to the directory. All memories and processes that use the directory take turns. If a process dies, its turn is free again. |
| File | All entities are published together. If a publication is interrupted, it is finished before the next read. |

This amends guardrail 7 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md): reads by id are
checked inside the step.

## Why

Guardrail 1 of ADR-0004 requires one atomic step.

## Consequences

- If two commits race, one commits and the other is Stale, on every backend (`RacingCommitTests`).
- Ram and File commits wait for each other, whatever they change. File reads only wait for a publication
  ([ADR-0012](0012-a-read-waits-for-a-publication.md)).
- On Ram, a read of all entities of one kind keeps the turn while it copies them (#75).
- The connection pool limits how many commits run at once on Postgres
  ([ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)).

## Rejected

- Conditional writes per entity through Marten's expected version: Marten applies it per kind of document, and a write
  without a read has no version.
- Advisory locks per entity id: commits would wait even if they don't compete for anything.
- A serializable session per branch: it keeps a transaction open as long as the branch lives.

## Measured

A commit on Ram while a reader reads all entities of one kind:

- It reaches 0,33–0,38× the rate it has without a reader.
- One commit waits 2,66 / 3,33 / 49,93 ms over 5 000 / 50 000 / 200 000 entities.
