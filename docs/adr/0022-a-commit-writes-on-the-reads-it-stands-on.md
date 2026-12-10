---
status: accepted
---

# A commit writes on the reads it stands on

`IStore.Write(saved, removed, read)` stages a writing that stands on what the commit read of the store's type:
a read that has moved refuses the writing with `DBConcurrencyException`, thrown by the store or out of the
batch that publishes the writing, and nothing of it is written. `Versions(ids)` stays the one question. A
store's methods each either answer or act, and the commit calls them in no order a store depends on.

On Postgres a store queues a Marten operation that asks the versions of the reads ahead of its writes, so the
commit sends every type's question and writes in one batch. Once the batch has run, the operation refuses it
with a `DBConcurrencyException` whose data holds the type's moved reads, and the commit answers Stale naming
every one of them. A store of Ram compares the reads it is handed before it stages the writing, and one of
File asks the type's index for their versions; a refused commit of either names its moved reads with `Versions(ids)`. Amends
[ADR-0010](0010-a-refusal-is-asked-about.md): a refusal that names no moved read is asked about too.
Amends the last consequence of [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md).

## Why

A method either answers or acts, as Bugayenko's builders and manipulators put it. The condition travels with
the command, as it does in DynamoDB's condition expressions, HTTP's `If-Match` and Marten's optimistic
concurrency, so one batch carries the question and the writes.

Postgres 16 in Docker on macOS, one thread, a `Post` and a `Comment` read by id and rewritten per commit, five
seconds of commits per figure, a Stale commit timed alone, the two builds run alternately. Before is
`Versions(ids, saved, removed)` at 5ce0517, which asked and staged in one call; after is this change, both
built in Release.

| A second, before / after | Round 1 | Round 2 | Round 3 | Median |
| --- | --- | --- | --- | --- |
| Read one type, then commit | 1 088 / 1 143 | 1 145 / 1 152 | 1 128 / 1 137 | 1 128 / 1 143 |
| Read two types, then commit | 683 / 830 | 696 / 873 | 706 / 868 | 696 / 868 (+25 %) |
| Commit without read | 1 651 / 1 676 | 1 703 / 1 719 | 1 634 / 1 687 | 1 651 / 1 687 |
| Stale commit | 1 834 / 1 635 | 1 913 / 1 660 | 1 921 / 1 679 | 1 913 / 1 660 (−13 %) |

A Stale commit that asked its reads again in a session of its own, at d532079, ran 1 144 a second against
1 878 at 5ce0517.

Against `main` at e23d214, which asked the versions in a statement of their own, read one type then commit rose
from 856 to 1 135 a second at 5ce0517.

## Consequences

- `PostgresCommitRoundTripTests.Commit_SendsOneBatch_AfterReadingTwoTypes` holds one batch of four statements
  for a commit that read and rewrote two types. It fails against 5ce0517, which sends a batch per type read.
  `Commit_SendsOneBatch_AfterARead` holds one batch of two statements after a read, and
  `Commit_SendsOneBatch_WritingTwoTypesItDidNotRead` one batch for types written without a read.
- `PostgresCommitRoundTripTests.Commit_SendsOneBatch_WhenAReadMoved` holds that a Stale commit sends its one
  batch and asks nothing again. It fails against d532079, which asked in a second session.
- A Stale commit on Postgres runs its writes in the batch and rolls them back, which leaves a dead tuple per row
  for vacuum, and its refusal travels as an exception through the commit, about 80 µs on this machine.
- A refusal that names no read, from a store of a type's own, is asked about in a session of its own, as a
  database's refusal is.
- `MemoryTests.Commit_ReportsStaleNamingOnlyTheMovedEntity_WhenItRewroteAnotherItRead` holds on every backend
  that the naming leaves out what the commit itself wrote.
- Every store honours the reads, a specialised one too; `ReadIds` names what to ask and `MovedReads` what
  contradicts a read. A store that ignores the reads commits over a moved read.
- A type the commit read without writing is written as a comparison: `Write` with nothing to save.
- File looks up the version of each read in the type's index, a search per read, before it stages the writing.
  A Stale File commit stages nothing.
- Ram compares each read once, in the store, so a commit on Ram and one on File are composed alike. A Stale commit
  on Ram travels as an exception, as it does on Postgres, about 30 µs on this machine.
- A Postgres commit holds the row locks of its writes for one batch, however many types it read.

## Considered Options

- `Versions(ids, saved, removed)`, asking and staging in one call — the method answered and acted, and its
  name said only the first.
- `Write`, then `Versions`, with a Postgres store holding its writes until asked — a commit sent one batch only
  when it called them in that order.
- A refused commit that asks its reads again in a session of its own — a round trip and a pooled connection
  more for every Stale commit.
- A check that raises in SQL and stops the batch ahead of the writes — the types after it go unasked, so the
  naming takes a second question, and a `DO` block per commit costs every commit with a read.
