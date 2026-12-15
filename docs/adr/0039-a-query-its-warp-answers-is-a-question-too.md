---
status: accepted
---

# A query its warp answers is a question too

A query asked in a branch is asked again through its warp, as a query without one is asked again by itself:

- `WarpedMemory` hands a query on to the memory inside, wrapped so that its warp answers it. The branch beneath notes
  one question, whoever answers.
- A question **opens what its warp reads past the recall**. `Bypasses` states it already
  ([ADR-0018](0018-a-warp-says-which-scopes-it-bypasses.md)): asked with scopes that cover nothing and note what they are
  asked for, a warp names every entity its own statement reads. The recall reads each under the id of all zeroes, which
  identifies nothing ([ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md)), so the commit rests on its revisions
  and no entity is fetched. The results of an aggregate count along, since `Bypasses` leaves them out. Amended by
  [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md): the warp is handed scopes that note what it asks for
  while it answers, and `Bypasses` is gone.
- On Postgres a warp is asked again **ahead of the commit's transaction, in a session the warp opens itself**. The
  transaction verifies the revisions its answer rests on ([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)).

## Why

Guardrail 6 of ADR-0004 puts the warp into the commit's transaction, so that its answer and the write are one step. The
revisions make them one already: whatever is written between the answer and the write moves a revision the transaction
verifies.

A warp counting the posts of one author by a statement, over 5 000 posts, pool of 12, two runs of three seconds each:

| Commits a second | Writers | Ahead of the transaction | Inside it |
| --- | --- | --- | --- |
| saving another entity | 1 | 194–314 | 148–204 |
| | 8 | 691–871 | 515–577 |
| saving a post, of another author | 1 | 12 and 139 | 39–41 |
| | 8 | 55–63 | 36–39 |

Inside, every commit pays for the statement once more. A statement that scans the posts in a serializable transaction
also conflicts with every commit that writes one, so Postgres refuses most of them and they run again: the median commit of
eight writers saving posts took 124–148 ms, against 17–20 ms. One writer saving posts ahead of the transaction varied
too much between its two runs to tell.

A warp's statement reads what is stored, in whichever session it asks: staged entities wait in the branch until the
commit publishes them.

## Consequences

- An entity a warp leaves out of its `Bypasses` changes unnoticed, as it passes every scope unnoticed. The documentation
  comments of `IAggregateWarp` and `IProjectionWarp` state it, and `AnswerVerifyingWarps` finds it where the query reads
  that entity.
- A commit notices what is written through a memory. Rows that something else writes into a table move no revision.
- A warp is deterministic as a query is: one that reads a clock answers Stale whenever it is asked again.
- `IWarps.Bypasses(query, scopes)` replaces `IWarps.Within(scopes)`, which says of no query what its warp reads. Of two
  warps given for one query, either one that bypasses the scopes lets the query answer itself within them.
- A warped query asked in a branch costs one more read of the store for each entity its warp reads past the recall.
- A warp reaches no session of the branch: one exists only while the commit writes. An application hands its warp the
  document store or the connection string.
- Amends guardrail 6 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md).

## Considered Options

- The warp asked again inside the commit's transaction, on the commit's session — the table. On Ram and File, where
  the commit holds the memory's one turn, a warp reading that memory would wait on it forever.
- Every commit asks every warped question again, whatever was written — needs no `Bypasses`, and costs every commit what a
  racing one costs now.
