---
status: accepted
---

# A commit writes on the reads it stands on

`IStore.Write(saved, removed, read)` stages a writing that stands on what the commit read of the store's type:
a read that has moved refuses the writing with `DBConcurrencyException`, thrown by the store or out of the
batch that publishes the writing, and nothing of it is written. `Versions(ids)` stays the one question, and a
refused commit names its moved reads with it. A store's methods each either answer or act, and the commit
calls them in no order a store depends on.

On Postgres a store queues a Marten operation that asks the versions of the reads ahead of its writes, so the
commit sends every type's question and writes in one batch; the operation refuses the batch once it has run.
`PatientCommitStep` takes that refusal as it takes the database's and names the moved reads in a session of its
own. Ram compares every read before it writes (`ComparedCommitStep`) and so answers Stale without a refusal.
File compares against the file it reads to stage the writing. Amends
[ADR-0010](0010-a-refusal-is-asked-about.md): a moved read is a refusal too. Amends the last consequence of
[ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md).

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
| Read one type, then commit | 1 102 / 1 147 | 1 128 / 1 165 | 1 167 / 1 162 | 1 128 / 1 162 |
| Read two types, then commit | 656 / 833 | 694 / 859 | 708 / 873 | 694 / 859 (+24 %) |
| Commit without read | 1 640 / 1 652 | 1 673 / 1 727 | 1 694 / 1 726 | 1 673 / 1 726 |
| Stale commit | 1 784 / 1 144 | 1 878 / 1 184 | 1 891 / 1 133 | 1 878 / 1 144 (−39 %) |

Against `main` at e23d214, which asked the versions in a statement of their own, read one type then commit rose
from 856 to 1 135 a second at 5ce0517.

## Consequences

- `PostgresCommitRoundTripTests.Commit_SendsOneBatch_AfterReadingTwoTypes` holds one batch of four statements
  for a commit that read and rewrote two types. It fails against 5ce0517, which sends a batch per type read.
  `Commit_SendsOneBatch_AfterARead` holds one batch of two statements after a read, and
  `Commit_SendsOneBatch_WritingTwoTypesItDidNotRead` one batch for types written without a read.
- A Stale commit on Postgres runs its writes in the batch, rolls them back, and asks its reads again in a second
  session: a round trip and a pooled connection more than at 5ce0517, and a dead tuple per row for vacuum.
- `MemoryTests.Commit_ReportsStaleNamingOnlyTheMovedEntity_WhenItRewroteAnotherItRead` holds on every backend
  that the naming leaves out what the commit itself wrote.
- Every store honours the reads, a specialised one too; `ReadIds` names what to ask and `MovedReads` what
  contradicts a read. A store that ignores the reads commits over a moved read.
- A type the commit read without writing is written as a comparison: `Write` with nothing to save.
- File reads a written type's file once, compares against it and stages from it. A Stale File commit reads that
  file and stages nothing.
- Ram compares each read twice in process: the commit step before the writing, and the store while it holds the
  writing.
- A Postgres commit holds the row locks of its writes for one batch, however many types it read.

## Considered Options

- `Versions(ids, saved, removed)`, asking and staging in one call — the method answered and acted, and its
  name said only the first.
- `Write`, then `Versions`, with a Postgres store holding its writes until asked — a commit sent one batch only
  when it called them in that order.
- A refusal that carries the moved reads, saving the second question — the exception would hand them out
  through a getter.
- A check that raises in SQL and stops the batch ahead of the writes — the types after it go unasked, so the
  naming takes the second question all the same, and a `DO` block per commit costs every commit with a read.
