---
status: accepted
---

# A commit writes on the reads it stands on

Amended by [ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md): the database compares the versions.

## Decision

`IStore.Write(saved, removed, read)` stages a writing that rests on what the commit read from that store. A moved
read refuses the writing with `DBConcurrencyException`, and nothing of it is written. `Versions(ids)` stays the one
question. Each method of a store either answers or acts. A refused commit answers Stale and names every moved read.

| Backend | How a store checks the reads |
| --- | --- |
| Postgres | It queues a Marten operation that asks the versions ahead of its writes. The commit sends every question and write in one batch. |
| Ram | It compares the reads before it stages the writing. |
| File | It asks the index for the version of each read, then stages. A Stale commit stages nothing. |

This amends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md) and [ADR-0010](0010-a-refusal-is-asked-about.md): a refusal that
names no moved read is asked about too.

## Why

The condition travels with the command, as in HTTP's `If-Match`. So one batch has the question and the writes.

## Consequences

- A Stale commit on Postgres rolls its writes back and leaves a dead tuple per row.
- A store that ignores the reads commits over a moved read, an added store too.
- An entity read without a write gets a `Write` with nothing to save.
- Stale leaves out the commit's own writes.

## Rejected

- `Versions(ids, saved, removed)`: one method that answered and acted.
- `Write`, then `Versions`, with writes held until asked: one batch only in that call order.
- Asking the reads again in a session of its own: one more round trip per Stale commit.
- A check that raises in SQL ahead of the writes: later entities go unasked.

## Measured

`PostgresCommitRoundTripTests` holds a commit to one batch, a Stale commit too.

Postgres 16 in Docker on macOS, one thread, Release. A `Post` and a `Comment` are read by id and rewritten per
commit. Five seconds per figure, median of three rounds. Before is `Versions(ids, saved, removed)` at 5ce0517.

| Commits a second | Before | After |
| --- | --- | --- |
| Read one kind of entity, then commit | 1 128 | 1 143 |
| Read two kinds of entity, then commit | 696 | 868 (+25 %) |
| Commit without read | 1 651 | 1 687 |
| Stale commit | 1 913 | 1 660 (−13 %) |

- A Stale commit that asked its reads again in a session of its own (d532079): 1 144 a second, against 1 878.
- `main` at e23d214 asked the versions in a statement of their own: 856 read-then-commits a second, against 1 135.
- A refusal travels as an exception: about 80 µs on Postgres, about 30 µs on Ram.
