---
status: accepted
---

# A type commit is written with the commit

ADR-0004's commit counters are entities of the memory. A commit writes a `TypeCommit` for every entity type it
writes, in its own write, so the record of a write reaches the medium exactly when the write does:

- A **question** reads every type commit before it is asked, and keeps those of the types it opened.
- **Before the turn**, a question whose types show a newer commit is asked again over the stores, beside the
  branch's staged changes as they stood at the first ask. An unchanged answer is confirmed at the commits read.
- **Inside the turn** the commit compares type commits alone. Where one moved in between, the commit leaves the turn,
  asks the question again and takes another turn.
- A type's commits are **spread** across records, and a commit writes one picked at random: Ram and File keep one
  record per type, Postgres 64.

On Postgres the serializable transaction of ADR-0009 orders a commit that read a type's records against one that
wrote one of them, so the comparison inside the turn holds without a lock of its own.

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

## Consequences

- Reads by id and fresh ids add one type commit to a commit's write; they stay as cheap as before.
- On Postgres each type a commit writes adds its type commit's upsert to the commit's one batch, so the batches
  [ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md) counts hold one statement more per type written.
- A Postgres store creates the `TypeCommit` document table like any other; a schema an application manages holds it.
- File keeps them in `TypeCommit.index` and its bodies, as it keeps every type.
- An aggregate's answer compares as a multiset of its elements, a projection's as its JSON in order: a projection
  holding a set whose order varies answers Stale.
- A question settles its stream in memory when first asked, so the use case reads exactly what was fingerprinted: a
  remembered `All` over a large type holds that type once. Asked again, it streams.
- An aggregate's fingerprint is the sum of its elements' hashes modulo 2^256, built while the stream runs.
- A commit reads the type commits once before the turn and once inside it, whatever the number of questions.
- A commit leaves the turn and asks again for as long as other commits keep writing its types; a branch whose
  questions span a type written without pause waits on it.
- Amends guardrails 4, 7 and 8 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md):
  counters are type commits, Ram and File take the memory's one turn (ADR-0009), and Postgres orders decisions by its
  serializable transaction.

## Considered Options

- A counter row per type on Postgres — the table above.
- An append-only log of commits per type — grows with every commit and needs pruning that conflicts in turn.
- Asking every question again inside the Postgres transaction — every commit pays for every question.
