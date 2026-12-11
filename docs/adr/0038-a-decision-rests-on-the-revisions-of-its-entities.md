---
status: accepted
---

# A decision rests on the revisions of its entities

ADR-0004's commit counters are entities of the memory: `Revision<Post>(Guid Id)` stands for all posts. What
the branch already does for an entity protects a question as well:

- A branch that saves or deletes a `Post` **saves a `Revision<Post>`** with it, in the same write.
- A question **reads the revisions** of every entity it opens, ahead of the entities. The commit rests on those reads as it
  rests on every read by id.
- Where a revision has moved, the commit is refused and the **branch asks its questions again**, over the stores and
  beside its staged changes as they stood at the first ask. An answer that changed makes the outcome Stale. Where all
  hold, the branch commits once more, resting on the revisions read while asking. Such commits of one memory follow
  one after another.
- Posts have 64 revisions, and a branch renews **one picked at random**, so commits that write posts meet seldom.
- A blueprint states the identity of its entity's revision along with that of the entity, so a revision is stored like
  any entity. `Committed` and `Stale` leave revisions unnamed.
- A memory **around another** hands a query on to the one inside, wrapped so that it answers from the outer recall:
  warps, scopes and blobs ([ADR-0037](0037-warps-stand-around-a-memory.md)) each do, so the branch beneath remembers
  the query as one question. A query its warp answers is one too ([ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md)).

The branch does all of this, so a backend brings its stores and its commit and knows of neither question nor revision.

## Why

A revision has to be as indivisible as the write it stands for: written apart from it, a reader can see the new
revision over the old data and keep a stale answer. Inside the commit's own write it is, on every backend, and the
protection of reads by id serves it with no new mechanism.

A single revision makes every commit writing a post write one row. Disjoint commits of posts on Postgres,
pool of 12, 400 commits:

| Writers | Before this ticket | A single revision | 64 revisions |
| --- | --- | --- | --- |
| 1 | 782–1 298 | 447–913 | 1 151–1 158 |
| 8 | 1 349–1 896 | 466–570 | 1 506–1 624 |
| 32 | 1 441–1 777 | 269–322 | 1 513–1 732 |

Commits a second, two or three runs each, with the session owning its transaction as it did before
[ADR-0020](0020-a-postgres-commit-owns-its-transaction.md).

An earlier form of this decision kept the versions of all entities in one table, and a question object compared them.
Milliseconds per commit at 5 000 posts, the better of two runs, beside main, where a commit protects reads by id alone:

| Commit | Backend | Main | One table | Revisions |
| --- | --- | --- | --- | --- |
| counts what nobody writes, 1 writer | File | 6.4 | 9.6 | 8.4 |
| | Postgres | 6.7 | 8.3 | 7.5 |
| counts what all write, 64 writers | File | 3.2 | 10.4 | 9.5 |
| | Postgres | 3.2 | 11.6 | 10.0 |
| reads `All`, 1 writer | File | 7.8 | 12.1 | 10.7 |
| | Postgres | 6.3 | 11.7 | 10.2 |
| saves alone, 64 writers | File | 2.8 | 4.4 | 4.5 |
| | Postgres | 0.18 | 0.21 | 0.23 |

Ram stays within 3 ms for each of them. On Postgres a revision is verified in the commit's one batch, and a table for
each entity keeps commits of other entities out of the way, so the commit needs no read of its own inside its transaction.

## Consequences

- A commit that writes posts adds one revision of posts to its write. On Postgres that is one upsert more in the commit's one
  batch ([ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md)).
- Postgres keeps a small document table more for each entity, and File a small index; a schema an application
  manages holds those tables.
- A branch stages the revision it renews at its commit, so that a question asked after a save rests on the stored version
  of all 64.
- The questions of one branch rest on the revisions together: where one moved, all of them are asked again.
- An aggregate's answer compares as a multiset of its elements, a projection's as its JSON in order: a projection
  holding a set whose order varies answers Stale.
- A question settles its stream in memory when first asked, so the use case reads exactly what was fingerprinted: a
  remembered `All` over many posts holds them once. Asked again, it streams.
- An aggregate's fingerprint is the sum of its elements' ids by value modulo 2^128, built while the stream runs. Each
  nested value is shown as what it is.
- A question that throws when asked again is answered differently: the commit is Stale.
- Two answers are the same where they show the same values, a union the outcome it holds. An answer that shows none
  answers Stale once another commit wrote an entity it opened: a blob in the result of a query, whose details and raw
  data its methods hand out, a lookup's groups, and whatever JSON refuses. `All` over blobs compares their heads.
- A stream read past any query is a question about what the branch beneath streams: behind a scope that states no
  condition, that is every one of the entities. A query asked within the scope is compared by its scoped answer.
- A commit asks again for as long as other commits keep writing its entities; a branch whose questions span entities
  written without pause waits on it.
- A memory without a blueprint for an entity states no revision for it; saving such an entity throws, as it did.
- Amends guardrails 3, 4, 7 and 8 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md):
  a collection inside a projection compares in its order, counters are revisions, Ram and File take the memory's
  one turn (ADR-0009), and Postgres orders decisions by its serializable transaction.

## Considered Options

- A single revision — the first table.
- The versions of all entities in one table — the second table. It named an entity by the hash of its
  name, and needed an object for the question and a commit for the comparison.
- An append-only log of commits for each entity — grows with every commit and needs pruning that conflicts in turn.
- Asking every question again inside the Postgres transaction — every commit pays for every question.
