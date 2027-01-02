---
status: accepted
---

# A query that its warp answers is a question too

## Decision

If a warp answered a query in a branch, the query is asked again through that warp.

- A branch first notes the revisions ([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)) of every
  entity that the warp reads, and then runs the warp. The scopes that the warp asks for name these entities.
- On Postgres, a warp is asked again before the commit's transaction, in its own session. The transaction checks the
  revisions.

If a branch has saved or deleted an entity that a warp reads, the query answers itself.

## Why

If the revisions were noted after the warp, another commit could come in between. The branch would then commit on an
outdated count.

A warp in SQL can't see what its branch has staged.

## Consequences

- Rows written past a memory move no revision.
- A warp must be deterministic. One that reads a clock always gives `Stale`.
- In a branch, the first query of its class in a memory runs its warp twice. Later ones run it once.
- A branch reads all results of an aggregate's warp before it returns the first.

## Rejected

- Asking the warp again inside the transaction: a scan there conflicts with every write, and on Ram and File it waits
  forever.
- Each warp lists its entities in advance: the scopes already say it, and a list can be wrong.
- Writing the staged changes first: other branches would wait for the open transaction.
- Handing them to the warp: every author would have to merge them in SQL.

## Measured

A warp counts the posts of one author with a statement. 5 000 posts, pool of 12, two runs of three seconds each.

| Commits a second | Writers | Before the transaction | Inside it |
| --- | --- | --- | --- |
| saving another entity | 1 | 194–314 | 148–204 |
| | 8 | 691–871 | 515–577 |
| saving a post, of another author | 1 | 12 and 139 | 39–41 |
| | 8 | 55–63 | 36–39 |

With eight writers saving posts, the median commit took 124–148 ms inside the transaction, and 17–20 ms before it.

### Revisions noted before the warp

Release, macOS, Postgres, 50 000 entities. A branch counts them through a warp, saves another entity and commits. Median
milliseconds of three runs, before → after:

| Commit | Time |
| --- | --- |
| The first of a memory | 63.6–71.4 → 61.1–71.6 |
| Each later one | 29.9–31.9 → 31.0–32.2 |

Both differences are within the spread of the runs.
