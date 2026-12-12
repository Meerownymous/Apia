---
status: accepted
---

# A verifying blueprint has a memory ask each query twice

A `DeterminismVerifyingBlueprint` imprints a memory that asks each query twice within one turn, compares the two
answers as a commit does ([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)) and throws an
`InvalidOperationException` naming the query where they differ. A memory without it asks each query once, on every
backend. A test gives the blueprint to a memory of any backend, and `Apia.Tests` does so in its fixtures
([ADR-0005](0005-every-backend-behaves-the-same.md)).

```csharp
new RamMemory(
    new DeterminismVerifyingBlueprint(
        new ShopBlueprint()
    )
);
```

## Why

A commit goes stale where a question answers differently when asked again. A query that differs by itself, through a
clock, a random value or an unsorted collection inside a projection, sends commits stale for no write. A commit asks
its questions again only after a revision has moved, so one test of a single process never shows it, and under load it
shows as conflicts nobody wrote. A memory that asks twice shows it in the test, with the name of the query.

Asked twice every time, a read costs twice and a commit beside a reader waits for the reader's two asks. That is
no cost for a test, and one a memory in use does not carry; so the check belongs to the test, and a blueprint brings it
because a memory is composed of blueprints ([ADR-0033](0033-a-memory-is-composed-of-blueprints.md)).

## Decisions

- **A blueprint imprints it.** `Imprinted` lays a `DeterminismVerifyingMemory` around the memory the blueprint
  imprints, beneath the `WarpedMemory` that `ImprintedMemory` lays around everything. `WarpedMemory` hands every query
  down, wrapped, whether a warp answers it or not, so a warp is asked twice with its query and throws, naming the
  query, where its two answers differ. A warp is a question too (ADR-0039), and its recall reads are noted for the
  question once. A backend knows nothing of it.
- **A query nested in a query is asked twice along with it.** The nested query is asked through the recall the outer
  one is handed, which stands below the memory. The cost is twofold at any depth.
- **One turn of its own.** The memory holds a guard of its own over both asks, and a commit through a branch of it
  takes the same guard. A commit of another branch lands before the first ask or after the second. The reads of the
  asks take the turn of the backend as they do without it.
- **Staged changes.** The wrapped query is one query of the branch, answered over the staged changes as they were when it
  began, so both asks see them alike, and the branch notes it as one question. The commit asks it again once, unverified.
- **Same instances, else a fingerprint.** Two answers that hold the very instances in the same order agree at once. Any
  other pair is compared by `AggregateFingerprintQuery`: an aggregate as a multiset, a projection, as the one result of
  an aggregate, as its JSON in order. A fingerprint of every result costs about ten times a plain ask at 50 000 results.
- **An answer that shows no values passes.** The fingerprint of such an answer (a blob in the result, a lookup's groups,
  whatever JSON refuses) differs from itself, and where the first answer's fingerprint differs from its own second
  computation nothing can be said, so the query passes. One such element lets the whole answer pass.
- **A query that throws.** A throw on the first ask is the query's own. A throw on the second ask, after an answer, is
  an `InvalidOperationException` naming the query, with the throw inside; a cancellation passes as it is.
- **Reads of entities are no queries.** `Entity`, `All` and `Matching` of a recall are not asked twice.

## Consequences

- A query is held to its remarks on `IAggregateQuery` and `IProjectionQuery` in every test that gives the blueprint to
  its memory, on Ram, File and Postgres alike.
- A query that counts its asks sees two in such a test and one in a memory without the blueprint.
- A memory without the blueprint is as fast as before, and its commits do not wait for a reader.
- A query that asks the memory it is asked of, instead of the recall it is handed, waits for the turn it holds and never returns.
- A test that builds its memory without the blueprint checks nothing.
- A projection result that holds one mutable instance and changes it passes where the instance is the same.

Measured on Ram, milliseconds a call at 50 000 posts, two or three runs each:

| Call | Before | Outside the warps, a fingerprint of every result | Outside the warps, same instances first | Below the warps, same instances first |
| --- | --- | --- | --- | --- |
| Projection through the recall | 4.0–6.8 | 6.9–13.1 | 6.8–7.7 | 8.2–10.0 |
| Aggregate through the recall | 3.2–6.1 | 47–60 | 8.1–8.3 | 10.9–11.4 |
| A branch asking and committing | 12–15 | 20–21 | 19.9–20.2 | 22.7–26.1 |

## Considered Options

- Ram asks every query twice by itself — it doubled every read of a memory in use (3.1 ms to 6.4 ms at 50 000 posts) and
  held its turn, so that a commit beside a reader waited for a whole read (5.1 ms against 0.02 ms).
- Ram asks the first query of each kind twice — a kind is what a query prints as, since the warps and the scoping hand
  every query down in a wrapper of their own. Queries made of a lambda are one kind, an answer on an empty memory
  verifies a kind that compared nothing, and one that differs only for later entities passes.
- The check at the commit — a commit asks its questions again only after a revision has moved, so a query that differs
  by itself meets no second ask in a quiet process; asking at every commit needs the questions, which the branch keeps.
- The decorator outside the warps — it measures like the form below them, but a warp finds its query by its class,
  and a wrapper around the query hides it.
- The reads of the first ask recorded and played to the second — it needs no turn, but a second ask that reads in
  another order, or by a condition that has no key, diverges.
- Two asks beside each other, with no turn held — a commit of another branch between them differs the answers of a
  deterministic query. A reader of a whole type beside a stream of commits threw within seconds.
- Two asks beside each other, a counter of commits read before and after, and both asked again where it moved — one
  commit lands every 30 µs under a stream of blind writes, an ask pair takes 6 ms, and the asks never settle.
- Asking again once more where the answers differ — a query that flips between two answers passes.
- A second ask through the branch's own recall — the branch notes two questions where the use case asked one, and `Stale`
  names the query twice.
