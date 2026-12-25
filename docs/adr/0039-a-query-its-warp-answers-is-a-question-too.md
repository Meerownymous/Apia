---
status: accepted
---

# A query its warp answers is a question too

Amended by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md): the warp is handed noting scopes, and
`Bypasses` is gone.
Amended by [ADR-0086](0086-a-warp-answers-once-its-reads-are-noted.md): the revisions are noted ahead of the warp.

## Decision

A query asked in a branch is asked again through its warp.

- `WarpedMemory` hands the query to the memory inside together with its warp.
- The recall reads each entity the warp reads past it under the id of all zeroes
  ([ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md)). The commit rests on its revisions, and no entity is
  fetched.
- On Postgres a warp is asked again ahead of the commit's transaction, in a session of its own. The transaction
  verifies the revisions ([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)).

## Why

Guardrail 6 of ADR-0004 put the warp into the commit's transaction. The revisions make answer and write one step
already.

Inside the transaction every commit pays for the statement again. A statement that scans the posts there conflicts with
every commit that writes one.

## Consequences

- A commit notices what is written through a memory. Rows written past it move no revision.
- A warp is deterministic: one that reads a clock answers `Stale` whenever it is asked again.
- A warp reaches no session of the branch.
- Amends guardrail 6 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md).

## Rejected

- The warp asked again inside the transaction: slower, and on Ram and File it waits forever.
- Every commit asks every warped query again: every commit pays what a racing one pays.

## Measured

A warp counting the posts of one author by a statement, 5 000 posts, pool of 12, two runs of three seconds each.

| Commits a second | Writers | Ahead of the transaction | Inside it |
| --- | --- | --- | --- |
| saving another entity | 1 | 194–314 | 148–204 |
| | 8 | 691–871 | 515–577 |
| saving a post, of another author | 1 | 12 and 139 | 39–41 |
| | 8 | 55–63 | 36–39 |

The median commit of eight writers saving posts took 124–148 ms inside, 17–20 ms ahead.
