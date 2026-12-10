---
status: accepted
---

# A decision rests on the revisions of its types

ADR-0004's commit counters are entities of the memory: `Revision<T>(Guid Id)` stands for all entities of type T. What
the branch already does for an entity protects a question as well:

- A branch that saves or deletes a `Post` **saves a `Revision<Post>`** with it, in the same write.
- A question **reads the revisions** of every type it opens, ahead of the type. The commit rests on those reads as it
  rests on every read by id.
- Where a revision has moved, the commit is refused and the **branch asks its questions again**, over the stores and
  beside its staged changes as they stood at the first ask. An answer that changed makes the outcome Stale. Where all
  hold, the branch commits once more, resting on the revisions read while asking. Such commits of one memory follow
  one after another.
- A type has 64 revisions, and a branch renews **one picked at random**, so commits of one type meet seldom.
- A blueprint states the identity of its type's revision along with that of the type, so a revision is stored like
  any entity. `Committed` and `Stale` leave revisions unnamed.
- A memory **around another** hands a query on to the one inside, wrapped so that it answers from the outer recall:
  warps, scopes and blobs ([ADR-0037](0037-warps-stand-around-a-memory.md)) each do, so the branch beneath remembers
  the query as one question.

The branch does all of this, so a backend brings its stores and its commit and knows of neither question nor revision.

## Why

A revision has to be as indivisible as the write it stands for: written apart from it, a reader can see the new
revision over the old data and keep a stale answer. Inside the commit's own write it is, on every backend, and the
protection of reads by id serves it with no new mechanism.

One revision per type makes every commit writing that type write one row. Disjoint commits of one type on Postgres,
pool of 12, 400 commits:

| Writers | Before this ticket | One revision per type | 64 revisions per type |
| --- | --- | --- | --- |
| 1 | 782–1 298 | 447–913 | 1 151–1 158 |
| 8 | 1 349–1 896 | 466–570 | 1 506–1 624 |
| 32 | 1 441–1 777 | 269–322 | 1 513–1 732 |

Commits a second, two or three runs each, with the session owning its transaction as it did before
[ADR-0020](0020-a-postgres-commit-owns-its-transaction.md).

An earlier form of this decision kept the versions of all types in one table, and a question object compared them.
Milliseconds per commit at 5 000 posts, the better of two runs, beside main, where a commit protects reads by id alone:

| Commit | Backend | Main | One table | Revisions |
| --- | --- | --- | --- | --- |
| counts a type nobody writes, 1 writer | File | 6.4 | 9.6 | 8.4 |
| | Postgres | 6.7 | 8.3 | 7.5 |
| counts the type all write, 64 writers | File | 3.2 | 10.4 | 9.5 |
| | Postgres | 3.2 | 11.6 | 10.0 |
| reads `All`, 1 writer | File | 7.8 | 12.1 | 10.7 |
| | Postgres | 6.3 | 11.7 | 10.2 |
| saves alone, 64 writers | File | 2.8 | 4.4 | 4.5 |
| | Postgres | 0.18 | 0.21 | 0.23 |

Ram stays within 3 ms for each of them. On Postgres a revision is verified in the commit's one batch, and a table for
each type keeps commits of other types out of the way, so the commit needs no read of its own inside its transaction.

## Consequences

- Each type a commit writes adds one revision to its write. On Postgres that is one upsert more in the commit's one
  batch ([ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md)).
- Postgres keeps a small document table more for each entity type, and File a small index; a schema an application
  manages holds those tables.
- The questions of one branch rest on the revisions together: where one moved, all of them are asked again.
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
- A commit asks again for as long as other commits keep writing its types; a branch whose questions span a type
  written without pause waits on it.
- A memory without a blueprint for a type states no revision for it; saving such a type throws, as it did.
- Amends guardrails 3, 4, 7 and 8 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md):
  a collection inside a projection compares in its order, counters are revisions, Ram and File take the memory's
  one turn (ADR-0009), and Postgres orders decisions by its serializable transaction.

## Considered Options

- One revision per type — the table above.
- The versions of all types in one table, an entity for each — the second table. It named a type by the hash of its
  name, and needed an object for the question and a commit for the comparison.
- An append-only log of commits per type — grows with every commit and needs pruning that conflicts in turn.
- Asking every question again inside the Postgres transaction — every commit pays for every question.
