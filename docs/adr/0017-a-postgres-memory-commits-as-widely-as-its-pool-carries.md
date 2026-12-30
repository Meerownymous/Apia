---
status: accepted
---

# A turn limits how many commits a Postgres memory runs at once

Amended by [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): a memory composed from a
connection string chooses the size of the pool and the width of the turn.

## Decision

You compose a Postgres memory with an `IGuard`, a turn that its commits take. The composition chooses how wide the turn
is. The width sets how many commits run at once. A commit takes the turn for each attempt, within the waiting time of
[ADR-0010](0010-a-refusal-is-asked-about.md). If it is refused, it gives the turn back while Apia checks whether its
reads still hold.

## Why

A transaction needs a connection for as long as it runs. If more commits run than the pool has connections, refused
commits queue for a connection, and throughput collapses.

## Consequences

- If the turn is wider than the pool, throughput collapses. The best width depends on the workload.
- Reads don't take the turn ([ADR-0012](0012-a-read-waits-for-a-publication.md)).
- `PostgresMemoryTests` checks that a turn of two never runs more than two transactions at once.
- A `ProcessGuard` limits one process. A `DatabaseGuard` sets one width for all processes that use the same database
  ([ADR-0073](0073-a-turn-on-a-database-stays-with-the-process-that-uses-it.md)).

## Rejected

- Longer waits between attempts: only 9,1 commits a second.
- Take the width of the turn from the connection string: the best width differs from the pool size.

## Measured

Pool of 40, 64 units of work:

| Turn width | Commits a second |
| --- | --- |
| 64, unbounded | 23,9 |
| 40, the pool | 1 672 |
| 20, half the pool | 1 808 |
