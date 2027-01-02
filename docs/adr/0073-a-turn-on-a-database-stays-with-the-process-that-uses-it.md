---
status: accepted
---

# A turn on a database stays with the process that uses it

## Decision

A `DatabaseGuard` holds the slots of its turn through one connection per process. A slot stays with the process while
its callers use it. The process gives a slot back after 5 ms without use. It also gives a slot back once it has held it
for a second, and then leaves that slot to the others for 10 ms.

## Why

A separate lock would cost each commit two round trips. If each process had its own turn, four processes could ask the
database for more connections than it has (#88). The `ProcessGuard` of
[ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md) only limits one process.

## Consequences

- A single process commits as fast as with a `ProcessGuard`.
- A process opens one connection for the turn in addition to its pool. It closes it while it holds no slot.
- Only one caller of a process asks the database at a time.
- A caller of another process waits about a second for a slot of a busy process.
- If a process stops, its connection ends and frees its slots.
- If the connection fails, its slots are free at once, while the work that held them continues.

## Rejected

- A lock for each commit, on its own connection: 42 % of a `ProcessGuard`, and four processes took all 100 connections.
- A lease of 100 ms: 84 % of a `ProcessGuard` at 64 commits at once.
- Every waiting caller asks the database: they kept the connection busy, so giving slots back had to wait.

## Measured

Postgres 16 in Docker on macOS, Release, commits of one new entity, width 20, median of three runs of 2 s. Commits a
second, one process with a pool of 20:

| Commits at once | `ProcessGuard` | A lock for each commit | `DatabaseGuard` |
| --- | --- | --- | --- |
| 1 | 2 672 | 1 083 | 2 706 |
| 8 | 9 178 | 3 852 | 9 067 |
| 64 | 11 920 | 5 402 | 12 007 |

Four processes over one database, each with a pool of 20, or of 5 with a gate of 5. The last column shows the most
connections that were open during the run with 64 commits at once:

| Four processes | 8 at once | 64 at once | Connections |
| --- | --- | --- | --- |
| `ProcessGuard` of 5 each | 5 697 | 6 226 | 20 |
| `ProcessGuard` of 20 each | 7 182 | 3 144 | 64 |
| A lock for each commit | 3 418 | 2 240, 38 refused with 53300 | 100, the server's limit |
| `DatabaseGuard`, gate of 5 | 7 061 | 5 752 | 24 |
| `DatabaseGuard`, gate of 20 | 6 986 | 4 666 | 26 |
