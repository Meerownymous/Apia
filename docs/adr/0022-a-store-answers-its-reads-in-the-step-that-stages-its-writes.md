---
status: accepted
---

# A store answers its reads in the step that stages its writes

`IStore.Versions(ids, saved, removed)` answers the versions of the ids a commit read and stages the commit's
writes in one step; it replaces `Write`. A commit step stages every type, compares the answers, and publishes
the writing of a Committed outcome only: Ram drops the held writings of a Stale one, File discards its files,
and Postgres leaves its transaction uncommitted. `Versions(ids)` stays the question that stages nothing,
which `PatientCommitStep` asks after a refusal.

On Postgres the question is a Marten storage operation queued ahead of the writes, so it goes out in their
batch and reads the versions they replace. A type the commit wrote without reading queues its writes for the
next batch, the commit's last at the latest. A commit after a read sends one batch where it sent a query and a
batch. Amends the last consequence of [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md).

## Why

On Docker on macOS a round trip costs about 200 µs, and a commit after a read spent one of its three on the
question alone. Postgres 16 in Docker on macOS, one thread, one `Post` read by id and rewritten per commit,
five seconds per figure, the two builds run alternately:

| Round | Read, then commit, a second: before | After |
| --- | --- | --- |
| 1 | 839 | 1 135 |
| 2 | 856 | 986 |
| 3 | 886 | 1 135 |
| Median | 856 | 1 135 (+33 %) |

A commit without a read and a point read take the same path before and after:

| Round | Commit without read, before / after | Point read, before / after |
| --- | --- | --- |
| 1 | 1 543 / 1 522 | 4 091 / 3 968 |
| 2 | 1 612 / 1 576 | 4 038 / 4 139 |
| 3 | 1 646 / 1 654 | 4 133 / 4 010 |

Before is `main` at e23d214, after is this change, both built in Release.

## Consequences

- `PostgresCommitRoundTripTests.Commit_SendsOneBatch_AfterARead` holds that a commit after a read sends one
  batch of two statements. It fails against e23d214, which sends the question first.
- A Stale commit on Postgres runs its writes and rolls them back; on Ram and File it stages them and drops
  them. The contract suite's Stale cases hold on every backend that nothing of a Stale commit is visible.
- `PostgresCommitRoundTripTests.Commit_SendsOneBatch_WritingTwoTypesItDidNotRead` holds that types written
  without a read share one batch.
- A commit of several entity types sends one batch per type it read, since each answer is read before the
  next type is staged, plus one for writes left queued after the last read. Before, it sent one query per type
  it read plus one batch.
- `MemoryTests.Commit_ReportsStaleNamingTheEntity_WhenACommitOfManyReadItBeforeItChanged` holds Stale on every
  backend for a commit large enough to take the set-based upsert on Postgres.
- A write the medium rejects throws, also when a read has moved: a Postgres constraint violation or a failing
  specialised store now runs before the comparison has answered, where before a moved read answered Stale
  first. The same holds on every backend.
- A File commit reads a written type's file once, where it read the index and then the file. A Stale File
  commit pays that read and the fsync'd pending file before it discards them, where it read the index alone.
- A Stale Postgres commit serialises and upserts its saves before the rollback, which leaves a dead tuple per
  row for vacuum.
- A Postgres commit that reads several types holds the row locks of the first type's writes across the later
  types' round trips, where all writes went out in the commit's last batch.
- A specialised store answers the versions of its type and stages its writes in the one call, and leaves the
  writes to the commit's publication, which drops those of a Stale outcome.

## Considered Options

- A check that raises inside the batch when a read moved, named afterwards by asking again — the comparison
  would move into every store, and raising from plain SQL needs a function in the database's schema.
- One batch for every type of a commit, with each store's answer read after the commit flushes — the answer
  would leave the store before it exists, through an object the commit step fills in later.
