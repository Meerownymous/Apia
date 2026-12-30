---
status: accepted
---

# A point read on Postgres sends one command

## Decision

A point read of a Postgres memory sends one command. This is true from the first read of an entity to the thousandth.

- At the first read and at the first commit, Marten creates the missing tables of all documents its store maps.
- Marten asks the database about each table once.
- A memory uses one session to read Marten's tables by id, and opens a new session for every other read.

This amends [ADR-0035](0035-a-postgres-memory-is-composed-as-ram-and-file-are.md).

## Why

If the table of an entity was missing, its first read also created that table. This took three round trips in a fresh
memory, and two once the memory had read another entity.

## Consequences

- A memory composed from a connection string maps an entity when it is first asked about it, and creates its table then.
- The session lives as long as the memory. Marten takes a pooled connection for each command, so reads run in parallel.
- With `UseStickyConnectionLifetimes`, a store gives a session one connection, and parallel reads on it fail.
- A write only creates its own table. Creating every table inside the transaction made `RacingCommitTests` take 3 min 45
  s. Now they take 50 s.
- At the first stream of an entity, Marten adds an unguarded table of versions to a session, so streams share no
  session.

## Rejected

- A read that treats a missing table as empty: Marten repeats a failed command three times. So the read sent four
  commands and took 385 ms.

## Measured

Postgres 16 in Docker on macOS, Release, 5 000 `Post` documents, 4 000 reads by id after 400 to warm up. We alternated
three runs each of main (636d0286) and this change, while other suites ran against the same server.

| A second | Before | After |
| --- | --- | --- |
| Point reads, one at a time | 3 241 – 3 809 | 3 475 – 4 078 |
| Point reads, 8 at once | 12 560 – 14 145 | 13 119 – 16 387 |
| Point reads, 64 at once | 17 233 – 18 073 | 17 931 – 18 585, once 7 897 |
| Commits of one post, one at a time | 1 924 – 1 948 | 1 637 – 2 018 |
| Commits of one post, 8 at once | 4 043 – 4 190 | 4 281 – 4 903 |

- A stream of the 5 000 posts took 9,8 – 11,2 ms before and 9,1 – 9,3 ms after.
- These are medians of twenty fresh memories on b418d1c. The first read took 27,2 ms before and 27,8 – 30,4 ms after.
  The second read took 0,56 ms before and 0,57 – 0,64 ms after.
