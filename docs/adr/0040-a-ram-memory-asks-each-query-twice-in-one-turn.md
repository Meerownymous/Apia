---
status: accepted
---

# A Ram memory asks each query twice in one turn

The memory of the stores in a `RamMemory` is a `DeterminismVerifyingMemory`: its recall, and the recall of every branch,
hands each query on wrapped in a query that asks it twice, compares the two answers as a commit does
([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)) and throws an `InvalidOperationException` naming
the query where they differ. File and Postgres ask each query once ([ADR-0005](0005-every-backend-behaves-the-same.md)).

## Why

A commit goes stale where a question answers differently when asked again. A query that differs by itself, through a
clock, a random value or an unsorted collection inside a projection, sends commits stale for no write, and only
a backend that asks twice shows it. Ram is the test backend and is cheap to ask twice.

## Decisions

- **Below the warps.** The decorator stands around `AsMemory`, beneath the `WarpedMemory` that `ImprintedMemory` lays
  around everything. `WarpedMemory` hands every query down, wrapped, whether a warp answers it or not, so a warp is asked
  twice with its query and throws, naming the query, where its two answers differ. A warp is a question too (ADR-0039),
  and its recall reads are noted for the question once.
- **A query nested in a query is asked twice along with it.** The nested query is asked through the recall the outer
  one is handed, which stands below the decorator. The cost is twofold at any depth.
- **One turn.** Both asks run inside one turn of the memory's guard, so a commit of another branch lands before the first
  ask or after the second. `TurnReusingGuard` lets the reads of the asks pass through the turn the asks hold; it knows the
  holder by the asynchronous flow of the work, so work that the query itself starts runs on that turn as well.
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

- A query is held to its remarks on `IAggregateQuery` and `IProjectionQuery` in every test on Ram.
- A query that counts its asks sees two on Ram and one on File and Postgres.
- A query holds the one turn of the memory for both asks, and commits of other branches wait for them.
- A task that a query starts runs on the turn of the query while the turn lasts, and takes a turn of its own once the turn has ended.
- A projection result that holds one mutable instance and changes it passes where the instance is the same.

Measured on Ram, milliseconds a call at 50 000 posts, two or three runs each:

| Call | Before | Outside the warps, a fingerprint of every result | Outside the warps, same instances first | Below the warps, same instances first |
| --- | --- | --- | --- | --- |
| Projection through the recall | 4.0–6.8 | 6.9–13.1 | 6.8–7.7 | 8.2–10.0 |
| Aggregate through the recall | 3.2–6.1 | 47–60 | 8.1–8.3 | 10.9–11.4 |
| A branch asking and committing | 12–15 | 20–21 | 19.9–20.2 | 22.7–26.1 |

## Considered Options

- The decorator outside the warps — it measures like the form below them (table), and before ADR-0039 it noted a warp's answer as a question on Ram alone.
- The decorator around `AsRecall` and the stores inside the memory — a query nested in a query asks twice at every level.
- Two asks beside each other, with no turn held — a commit of another branch between them differs the answers of a
  deterministic query. A reader of a whole type beside a stream of commits threw within seconds.
- Two asks beside each other, a counter of commits read before and after, and both asked again where it moved — one
  commit lands every 30 µs under a stream of blind writes, an ask pair takes 6 ms, and the asks never settle. The held
  turn lets a commit wait and guarantees that the reader finishes.
- Asking again once more where the answers differ — a query that flips between two answers passes.
- A second ask through the branch's own recall — the branch notes two questions where the use case asked one, and `Stale`
  names the query twice.
