---
status: accepted
---

# A query that its warp answers is a question too

Amended by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md): the warp gets noting scopes, and `Bypasses` is
gone.
Amended by [ADR-0086](0086-a-warp-answers-once-its-reads-are-noted.md): the revisions are noted before the warp answers.
Amended by [ADR-0089](0089-a-branch-answers-a-query-it-has-changed-itself.md): a query over changed entities
answers itself.

## Decision

If a warp answered a query in a branch, the query is asked again through that warp.

- `WarpedMemory` passes the query to the memory inside, together with its warp.
- A warp reads entities past the recall. The recall reads each of them under the id of all zeroes
  ([ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md)). So the commit depends on its revisions, and no entity is
  fetched.
- On Postgres, a warp is asked again before the commit's transaction, in its own session. The transaction checks the
  revisions ([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)).

## Why

Guardrail 6 of ADR-0004 put the warp into the commit's transaction. The revisions already make both one step.

Inside the transaction, every commit pays for the statement again. If the statement scans the posts there, it conflicts
with every commit that writes one.

## Consequences

- A commit only notices what is written through a memory. Rows written past it move no revision.
- A warp must be deterministic. One that reads a clock always gives `Stale`.
- A warp can't reach a session of the branch.
- Amends guardrail 6 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md).

## Rejected

- Asking the warp again inside the transaction: it is slower, and on Ram and File it waits forever.
- Every commit asks every warped query again: then each commit pays what only a racing one has to pay.

## Measured

A warp counts the posts of one author with a statement. 5 000 posts, pool of 12, two runs of three seconds each.

| Commits a second | Writers | Before the transaction | Inside it |
| --- | --- | --- | --- |
| saving another entity | 1 | 194–314 | 148–204 |
| | 8 | 691–871 | 515–577 |
| saving a post, of another author | 1 | 12 and 139 | 39–41 |
| | 8 | 55–63 | 36–39 |

With eight writers saving posts, the median commit took 124–148 ms inside the transaction, and 17–20 ms before it.
