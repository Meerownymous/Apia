---
status: accepted
---

# A Postgres connection goes back unreset

## Decision

A Postgres memory composed from a connection string hands its connections back to the pool unreset, as
`No Reset On Close=true` has it. A connection string that names the setting keeps its own.

A commit that an added store takes part in resets its connection after its transaction, with Npgsql's commands.

This amends [ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md), which rejected the unreset connection.

## Why

Npgsql's reset cost every commit seven commands. Apia's own settings are `set local`, and end with the transaction.

The objection of ADR-0057 is answered: an added store is the one writer that may leave a setting behind, and its commit
resets the connection.

## Consequences

- `PostgresCommitTests` holds that four commits on a pool of two see no setting an added store left.
- It holds too that a failed commit leaves no lock of an added store behind.
- A memory over a given Marten store keeps the reset of its connection string.
- A warp that sets a session setting leaves it on the connection; it sets it with `set local` in a transaction.
- The pool and the turn keep their size ([ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)).

## Rejected

- The reset commands in the batch of every commit: 3 % fewer saves than none, where Npgsql's cost 7 %.
- A second pool for commits: it doubles the connections a memory may hold.

## Measured

Postgres, Release, macOS, 50 000 posts, eight writers, rounds 3 to 5 of 2 s, two runs. A second:

| Postgres | Reset | Unreset |
| --- | --- | --- |
| Commits of one new post | 8 082–8 205 | 8 689–8 736 |
| Read a post, change it, commit | 5 067–5 151 | 5 554–5 669 |
| Count the posts of an author, then save one | 657–702 | 721–746 |
