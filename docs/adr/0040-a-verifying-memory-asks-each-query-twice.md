---
status: accepted
---

# A verifying memory asks each query twice

A `DeterminismVerifyingMemory` stands around a memory, asks each query of it twice, compares the two answers as a commit
does ([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)) and throws an `InvalidOperationException`
naming the query where they differ and nothing was written beside the asks. A memory without it asks each query once, on
every backend. A test puts it around a memory of any backend, and `Apia.Tests` and `Timelines.Tests` do so around every
memory they build, their fixtures and those of `Apia.Test.Shared` included
([ADR-0005](0005-every-backend-behaves-the-same.md)). The tests that count the asks of a memory build it plain.

```csharp
new DeterminismVerifyingMemory(
    new RamMemory(
        new ShopBlueprint()
    )
);
```

## Why

A commit goes stale where a question answers differently when asked again. A query that differs by itself, through a
clock, a random value or an unsorted collection inside a projection, sends commits stale for no write. A commit asks
its questions again only after a revision has moved, so one test of a single process never shows it, and under load it
shows as conflicts nobody wrote. A memory that asks twice shows it in the test, with the name of the query.

Asked twice, a read costs more than twice. That is no cost for a test, and one a memory in use does not carry; so the
check belongs to the test, around the memory the test builds.

## Decisions

- **A memory around the memory.** It takes any `IMemory`, a finished application memory included, and a backend and a
  blueprint know nothing of it.
- **The query goes down as it is.** Both asks hand the query itself to the memory, so a warp finds it, is asked twice
  with it and throws where its two answers differ. A query nested in a query is asked through the recall the outer one is
  handed, which stands below, so the cost is twofold at any depth.
- **Counted writes.** A `Save`, a `Delete` and a `Commit` of a branch of the verifying memory count as they start and as
  they finish. Two answers that differ beside one of them pass, and the first is the answer. Nothing waits, so commits run
  as concurrently as without the memory, and a query may write while it is asked.
- **Same instances, else a fingerprint.** Two answers that hold the very instances in the same order agree at once. Any
  other pair is compared by `AggregateFingerprintQuery`: an aggregate as a multiset, a projection, as the one result of
  an aggregate, as its JSON in order.
- **An answer that shows no values passes.** The fingerprint of such an answer (a blob in the result, a lookup's groups,
  whatever JSON refuses) differs from itself, and where the first answer's fingerprint differs from its own second
  computation nothing can be said, so the query passes. One such element lets the whole answer pass.
- **A query that throws.** A throw on the first ask is the query's own. A throw on the second ask, after an answer, is
  an `InvalidOperationException` naming the query, with the throw inside, unless a write ran beside the asks; a
  cancellation passes as it is.
- **Two questions, one name.** A branch notes each of the two asks as a question, so a commit asks a query twice again.
  Its `Stale` names a changed query as often as the use case asked it.
- **Reads of entities are no queries.** `Entity`, `All` and `Matching` of a recall are not asked twice.

## Consequences

- A query is held to its remarks on `IAggregateQuery` and `IProjectionQuery` in every test that puts the verifying memory
  around its memory, on Ram, File and Postgres alike.
- A query that counts its asks, and a test that counts the asks of a commit, see two.
- A query whose asks a write of the verifying memory runs beside is not checked that time.
- A write that goes past the verifying memory, to the memory inside or from another process, is not counted, and a
  deterministic query that reads it between its two asks throws.
- A test that builds its memory without the verifying memory checks nothing.
- A projection result that holds one mutable instance and changes it passes where the instance is the same.

Measured in a release build, milliseconds a call, without and with the verifying memory, one run:

| Call | Ram, 1 000 posts | Ram, 50 000 posts | File, 1 000 posts | Postgres, 1 000 posts |
| --- | --- | --- | --- | --- |
| Projection through the recall | 0.19 → 0.35 | 3.8 → 4.0 | 1.9 → 3.9 | 3.6 → 4.6 |
| Aggregate through the recall | 0.23 → 0.54 | 2.8 → 6.7 | 1.9 → 7.0 | 3.7 → 6.4 |
| A branch asking and committing | 0.37 → 0.74 | 5.6 → 10.5 | 2.3 → 4.5 | 4.7 → 5.0 |

## Considered Options

- Ram asks every query twice by itself — it doubled every read of a memory in use (3.1 ms to 6.4 ms at 50 000 posts).
- Ram asks the first query of each kind twice — a kind is what a query prints as, since the warps and the scoping hand
  every query down in a wrapper of their own. Queries made of a lambda are one kind, an answer on an empty memory
  verifies a kind that compared nothing, and one that differs only for later entities passes.
- The check at the commit — a commit asks its questions again only after a revision has moved, so a query that differs
  by itself meets no second ask in a quiet process; asking at every commit needs the questions, which the branch keeps.
- A blueprint that imprints the check beneath the warps — it reaches only memories built from blueprints the test hands
  in, and it wraps every query.
- One turn held over both asks, and over every commit — a query whose branch commits while it is asked waits for the
  turn and never returns, and the tests for concurrent commits run them one after another.
- The reads of the first ask recorded and played to the second — a second ask that reads in another order, or by a
  condition that has no key, diverges.
- Asking again once more where the answers differ — a query that flips between two answers passes.
