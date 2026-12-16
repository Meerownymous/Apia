---
status: accepted
---

# A point read on Postgres sends one command

## Decision

A point read of a Postgres memory sends one command, the first read of an entity as the thousandth.

- At the first read and the first commit, Marten creates the table of every document its store maps, where the table
  is missing.
- Marten asks the database about each table once.
- A memory reads Marten's tables by id through one session, and opens a session for every other read.

This amends [ADR-0035](0035-a-postgres-memory-is-composed-as-ram-and-file-are.md).

## Why

The first read of an entity whose table was missing created that table beside its own read. It sent three round trips
in a fresh memory, and two once the memory had read another entity.

## Consequences

- A memory composed from a connection string maps an entity when it is first asked about, and creates its table then.
- The session lives as long as the memory. Marten takes a pooled connection for each command, so reads run side by
  side.
- A store composed with `UseStickyConnectionLifetimes` gives a session one connection, and parallel reads on it fail.
- A write creates its own table alone. Creating every table inside the transaction made `RacingCommitTests` take
  3 min 45 s, where they take 50 s.
- Marten adds an unguarded table of versions to a session at the first stream of an entity, so streams share no
  session.

## Rejected

- A read that answers a missing table as empty: Marten repeats a failed command three times, so it sent four commands
  and took 385 ms.

## Measured

Postgres 16 in Docker on macOS, Release, 5 000 `Post` documents, 4 000 reads by id after 400 to warm up. Three runs
each of main (636d0286) and this change alternate, while other suites ran against the same server.

| A second | Before | After |
| --- | --- | --- |
| Point reads, one at a time | 3 241 – 3 809 | 3 475 – 4 078 |
| Point reads, 8 at once | 12 560 – 14 145 | 13 119 – 16 387 |
| Point reads, 64 at once | 17 233 – 18 073 | 17 931 – 18 585, once 7 897 |
| Commits of one post, one at a time | 1 924 – 1 948 | 1 637 – 2 018 |
| Commits of one post, 8 at once | 4 043 – 4 190 | 4 281 – 4 903 |

- A stream of the 5 000 posts took 9,8 – 11,2 ms before and 9,1 – 9,3 ms after.
- On b418d1c, the first read of a fresh memory took 27,2 ms before and 27,8 – 30,4 ms after, the median of twenty
  memories. The second took 0,56 ms and 0,57 – 0,64 ms.
