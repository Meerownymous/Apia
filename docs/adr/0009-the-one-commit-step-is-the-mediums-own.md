---
status: accepted
---

# The one commit step is the medium's own

A commit compares and writes in one step, and the backend makes that step indivisible:

- **Ram and File**: a memory's commits take turns, and a commit holds its turn across comparison and write.
- **Postgres**: a commit compares and writes in a serializable transaction of its own, and the database refuses one of two commits it cannot order. The branch's reads are then asked again to find the one the winner moved; [ADR-0010](0010-a-refusal-is-asked-about.md) retries a refusal that contradicts nothing. Reading through a branch holds nothing open.

This implements guardrail 1 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md) and amends guardrail 7: reads by id are checked inside the step.

For [ADR-0005](0005-every-backend-behaves-the-same.md), Ram and File also give:

- **Reads take the turn**, so a read sees a whole commit or none of it.
- **A File turn belongs to the directory**, so memories and processes over one directory take turns, and a process that dies leaves no turn behind.
- **File publishes all types as one**, and an interrupted publication is finished before the next read.

## Considered Options

- Conditional writes per entity via Marten's expected version — Marten applies it per document type, and a blind write carries no version.
- Advisory locks per entity id — commits competing for nothing would wait.
- A serializable session per branch — holds a transaction for the branch's life.

## Consequences

- Racing commits end as one commit and one **Stale** on every backend (`RacingCommitTests`); `CommitVisibilityTests` holds reads to whole commits.
- Ram and File commits wait for each other whatever types they touch: a throughput cost, with equal answers. File reads wait for a publication alone ([ADR-0012](0012-a-read-waits-for-a-publication.md)).
- On Ram a read of a whole type holds the turn while it copies. Beside such a reader a commit keeps 0,33–0,38× its idle rate; one commit waits 2,66 / 3,33 / 49,93 ms over 5 000 / 50 000 / 200 000 entities. Open in #75.
- [ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md) bounds Postgres commits by the connection pool.
- [ADR-0020](0020-a-postgres-commit-holds-its-own-transaction.md) has the commit hold that transaction itself.
