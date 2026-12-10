---
status: accepted
---

# A type version is written with the commit

ADR-0004's commit counters are entities of the memory. A commit writes a `TypeVersion` for every entity type it
writes, in its own write, so the record of a write reaches the medium exactly when the write does:

- A **question** reads every type version before it is asked, and keeps those of the types it opened.
- **Before the turn**, a question whose types show a newer version is asked again over the stores, beside the
  branch's staged changes as they stood at the first ask. An unchanged answer rests on the versions read from then
  on (`AnswerConfirmingCommit`).
- **Inside the turn** the commit compares versions alone, and reads only the records of its questions' types, by
  id (`TypeVersioningCommit`). Where one moved in between, the commit leaves the turn, asks the question again and
  takes another turn. Such overtaken commits of one memory follow one after another.
- The question is asked over a **snapshot** of the staged changes, at first and again, so a task saving meanwhile
  counts in neither answer. What it reads by id is protected by its answer.
- A type's versions are **spread** across records, and a commit writes one picked at random: Ram and File keep one
  record per type, Postgres 64.
- A memory **around another** hands a query on to the one inside, wrapped so that it answers from the outer recall:
  warps, scopes and blobs ([ADR-0037](0037-warps-stand-around-a-memory.md)) each do, so the branch beneath remembers
  the query as one question.

On Postgres the serializable transaction of ADR-0009 orders a commit that read a type's records against one that
wrote one of them, so the comparison inside the turn holds without a lock of its own. A commit carrying questions
turns sequential scans off in its transaction: the type versions' table is small enough for Postgres to scan it
whenever it may, and a scan locks the whole table against every commit, since every commit writes a record there.

## Why

The record has to be as indivisible as the write it records: written apart from it, a reader can see the new record
over the old data and keep a stale answer. Inside the commit's own write it is, on every backend, with no new
mechanism.

One record per type makes every commit writing that type write one row. Disjoint commits of one type on Postgres,
pool of 12, 400 commits:

| Writers | Before this ticket | One record per type | 64 records per type |
| --- | --- | --- | --- |
| 1 | 782–1 298 | 447–913 | 1 151–1 158 |
| 8 | 1 349–1 896 | 466–570 | 1 506–1 624 |
| 32 | 1 441–1 777 | 269–322 | 1 513–1 732 |

Commits a second, two or three runs each, with the session owning its transaction as it did before
[ADR-0020](0020-a-postgres-commit-owns-its-transaction.md).

Racers that each count a type nobody writes and save one post, Postgres, 200 commits, milliseconds, one run of each
variant over both Postgres memories:

| Racers | Without the question | Whole table read in the turn | Records by id | Records by id, sequential scans off |
| --- | --- | --- | --- | --- |
| 1 | 228–355 | 759–815 | 746–824 | 882–892 |
| 8 | 142–162 | 675–696 | 621–691 | 220–254 |
| 64 | 146–223 | 863–889 | 816–833 | 234–265 |

Eight racers and more gain from both steps together; a racer by itself pays for the statement that turns the scans off.
Postgres counted about 6 600 rolled back transactions over the run that read the whole table, and about 1 000 over the
run with sequential scans off.

## Consequences

- Reads by id and fresh ids add one type version to a commit's write; they stay as cheap as before.
- On Postgres each type a commit writes adds its type version's upsert to the commit's one batch, so the batches
  [ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md) counts hold one statement more per type written.
- A Postgres store creates the `TypeVersion` document table like any other; a schema an application manages holds it.
- File keeps them in `TypeVersion.index` and its bodies, as it keeps every type.
- An aggregate's answer compares as a multiset of its elements, a projection's as its JSON in order: a projection
  holding a set whose order varies answers Stale.
- A question settles its stream in memory when first asked, so the use case reads exactly what was fingerprinted: a
  remembered `All` over a large type holds that type once. Asked again, it streams.
- An aggregate's fingerprint is the sum of its elements' ids by value modulo 2^128, built while the stream runs. Each
  nested value is shown as the type it is.
- A question that throws when asked again is answered differently: the commit is Stale.
- Two answers are the same where they show the same values, a union the outcome it holds. An answer that shows none
  answers Stale once another commit wrote a type it opened: a blob in the result of a query, whose details and raw
  data its methods hand out, a lookup's groups, and whatever JSON refuses. `All` over blobs compares their heads.
- A stream read past any query is a question about what the branch beneath streams: behind a scope that states no
  condition, that is the whole type. A query asked within the scope is compared by its scoped answer.
- A commit reads the type versions once before the turn and once inside it, whatever the number of questions; inside
  the turn it reads the records of its questions' types alone, spread times their number. On Ram a commit carrying
  one question took 0,1 ms more for it, and one carrying 100 took 0,2–1,1 ms more; on File the difference stays within
  the spread between runs.
- A commit leaves the turn and asks again for as long as other commits keep writing its types; a branch whose
  questions span a type written without pause waits on it.
- Amends guardrails 3, 4, 7 and 8 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md):
  a collection inside a projection compares in its order, counters are type versions, Ram and File take the memory's
  one turn (ADR-0009), and Postgres orders decisions by its serializable transaction.

## Considered Options

- A counter row per type on Postgres — the table above.
- An append-only log of commits per type — grows with every commit and needs pruning that conflicts in turn.
- Asking every question again inside the Postgres transaction — every commit pays for every question.
