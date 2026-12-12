---
status: accepted
---

# A Postgres memory commits as widely as its pool carries

Amended by [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): a memory composed from a connection string chooses pool and turn width.

## Decision

A Postgres memory is composed with an `IGuard`, a turn its commits take. The composition chooses how wide the turn
is. The turn wraps each attempt inside the patience of [ADR-0010](0010-a-refusal-is-asked-about.md). A refused commit
gives the turn back while it asks whether its reads still hold.

## Why

A transaction holds a connection. Once more commits run than the pool has connections, refused ones queue for a
connection and throughput collapses.

## Consequences

- A turn wider than the pool collapses. The README names the bound. The best width depends on the workload.
- Reads stay outside the turn ([ADR-0012](0012-a-read-waits-for-a-publication.md)).
- `PostgresMemoryTests` holds that a turn of two runs at most two transactions at once.
- A `ProcessGuard` binds one process. A `DatabaseGuard` binds every process over one database to one width.
- Each turn held on the database is a session lock of Postgres. A process that stops gives its turns back.
- A commit pays two round trips for the turn on the database, and a connection beside the pool.

## Rejected

- Longer waits between attempts: 9,1 commits a second.
- Size the turn from the connection string: the best width differs from the pool size.

## Measured

Pool of 40, 64 units of work:

| Turn width | Commits a second |
| --- | --- |
| 64, unbounded | 23,9 |
| 40, the pool | 1 672 |
| 20, half the pool | 1 808 |

`DatabaseGuard` beside `ProcessGuard`, Release, after bundled commits (ADR-0069): pool of 20, width 20, commits of one
new entity, median of three runs of 3 s.
Two memories have a pool of 10 each and share the width of 20. A second:

| Commits at once | `ProcessGuard` | `DatabaseGuard`, one memory | `DatabaseGuard`, two memories |
| --- | --- | --- | --- |
| 1 | 2 743 | 1 144 | 1 148 |
| 8 | 9 401 | 4 040 | 3 942 |
| 64 | 12 589 | 5 406 | 4 110 |
