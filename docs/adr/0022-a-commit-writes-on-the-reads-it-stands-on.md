---
status: accepted
---

# A commit only writes if its reads still hold

Amended by [ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md): the database compares the versions.

## Decision

`IStore.Write(saved, removed, read)` stages a write that depends on what the commit read from that store. If one of
those reads has changed, the write is refused with `DBConcurrencyException`, and nothing of it is written.
`Versions(ids)` stays the only question. Each method of a store either answers or acts. A refused commit answers Stale
and names every changed read.

| Backend | How a store checks the reads |
| --- | --- |
| Postgres | It queues a Marten operation that asks for the versions before its writes. The commit sends every question and write in one batch. |
| Ram | It compares the reads before it stages the write. |
| File | It asks the index for the version of each read, then stages. A Stale commit stages nothing. |

This amends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md) and
[ADR-0010](0010-a-refusal-is-asked-about.md): Apia also checks the reads if a refusal names no changed read.

## Why

The condition is sent along with the command, as in HTTP's `If-Match`. So one batch contains both the question and the
writes.

## Consequences

- A Stale commit on Postgres rolls its writes back and leaves one dead tuple per row.
- If a store ignores the reads, it commits even though a read has changed. That includes an added store.
- If a branch read an entity but doesn't write it, its store gets a `Write` with nothing to save.
- Stale doesn't list the commit's own writes.

## Rejected

- `Versions(ids, saved, removed)`: one method would both answer and act.
- `Write`, then `Versions`, with the writes kept back until then: this only gives one batch if they are called in that
  order.
- Check the reads again in a separate session: one more round trip per Stale commit.
- A check that raises an error in SQL before the writes: the entities after it are never checked.

## Measured

`PostgresCommitRoundTripTests` checks that a commit sends one batch, even if it is Stale.

Postgres 16 in Docker on macOS, one thread, Release. Each commit reads a `Post` and a `Comment` by id and rewrites them.
Five seconds per figure, median of three rounds. Before is `Versions(ids, saved, removed)` at 5ce0517.

| Commits a second | Before | After |
| --- | --- | --- |
| Read one kind of entity, then commit | 1 128 | 1 143 |
| Read two kinds of entity, then commit | 696 | 868 (+25 %) |
| Commit without read | 1 651 | 1 687 |
| Stale commit | 1 913 | 1 660 (−13 %) |

- A Stale commit that checked its reads again in a separate session (d532079): 1 144 a second, against 1 878.
- `main` at e23d214 asked for the versions in a separate statement: 856 read-then-commits a second, against 1 135.
- A refusal is thrown as an exception, which costs about 80 µs on Postgres and about 30 µs on Ram.
