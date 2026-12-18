---
status: accepted
---

# A turn on a database stays with the process that uses it

## Decision

A `DatabaseGuard` holds the slots of its turn through one connection of its process. A slot stays with the process
while its callers use it. The process gives a slot back once it lay unused for 5 ms, or once it held it for a second.
It then leaves that slot to the others for 10 ms.

## Why

We do not want a commit to pay two round trips for its turn. We do not want four processes to ask the database for
more connections than it has (#88). [ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md) bound
the turn to one process.

## Consequences

- One process commits as fast as with a `ProcessGuard`.
- A process opens one connection for the turn beside its pool, and closes it while it holds no slot.
- One caller of a process asks the database at a time.
- A caller of another process waits about a second for a slot of a busy one.
- A process that stops ends its connection, and Postgres gives its slots back.
- A connection that fails gives its slots back at once, while the work that held them runs on.

## Rejected

- A lock for each commit, on a connection of its own: 42 % of a `ProcessGuard`, and four processes took all 100
  connections.
- A lease of 100 ms: 84 % of a `ProcessGuard` at 64 commits at once.
- Every waiting caller asks the database: the waiting callers kept the connection busy, and the slots waited behind them.

## Measured

Postgres 16 in Docker on macOS, Release, commits of one new entity, width 20, median of three runs of 2 s. Commits a
second, one process with a pool of 20:

| Commits at once | `ProcessGuard` | A lock for each commit | `DatabaseGuard` |
| --- | --- | --- | --- |
| 1 | 2 672 | 1 083 | 2 706 |
| 8 | 9 178 | 3 852 | 9 067 |
| 64 | 11 920 | 5 402 | 12 007 |

Four processes over one database, each with a pool of 20, or of 5 with a gate of 5. Connections are the most this
run opened at 64 commits at once:

| Four processes | 8 at once | 64 at once | Connections |
| --- | --- | --- | --- |
| `ProcessGuard` of 5 each | 5 697 | 6 226 | 20 |
| `ProcessGuard` of 20 each | 7 182 | 3 144 | 64 |
| A lock for each commit | 3 418 | 2 240, 38 refused with 53300 | 100, the server's limit |
| `DatabaseGuard`, gate of 5 | 7 061 | 5 752 | 24 |
| `DatabaseGuard`, gate of 20 | 6 986 | 4 666 | 26 |
