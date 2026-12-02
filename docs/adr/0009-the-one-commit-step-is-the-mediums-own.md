---
status: accepted
---

# The one commit step is the medium's own

A commit compared what its branch had read against the stores and then wrote, with nothing holding the
two together. Two commits reading one entity at the same instant both passed the comparison and both
wrote, and the branch that lost was told it had committed. We decided that the comparison and the write
are one step, and that what makes the step indivisible belongs to the backend:

- **In process** (Ram, File) the commits of one memory take their turn, and a commit holds its turn
  across the comparison and the write alike.
- **On Postgres** the commit opens a serializable transaction of its own and does both inside it. The
  database refuses one of two commits whose reads and writes cannot be ordered, and that refusal becomes
  **Stale**. A refusal names nothing, so the branch's reads are asked once more in a transaction of their
  own to find which of them the winning commit moved.

The branch's own session stays outside that transaction, so reading through a branch holds nothing open.
Guardrail 1 of ADR-0004 is what this implements; guardrail 7 of the same ADR is amended by it, because
reads by id are no longer checked by conditional writes per entity.

## Considered Options

- **Conditional writes per entity**, through Marten's expected-version write. Rejected after measuring
  it: Marten emits the `mt_version` guard only for a document type that opted in with
  `UseOptimisticConcurrency`, and the flag then applies to every write of that type. Apia also writes
  blind, for an entity a branch never read, and such a write carries no version for the guard to compare.
  Marten offers no per-operation conditional write, so the mechanism cannot be had at the granularity
  this needs.
- **Optimistic concurrency on every type, with a version fetched at commit for a blind write.** Rejected:
  a blind overwrite could then go stale on Postgres and never in process, which ADR-0005 counts a defect.
- **Advisory locks per entity id inside the commit transaction.** Rejected: commits competing for nothing
  would wait on each other, which is what guardrail 7 of ADR-0004 exists to avoid.
- **A serializable session for the whole branch.** Rejected for the reason ADR-0004 already gives: it
  holds a transaction open for as long as the branch lives.

## Consequences

Two commits racing for one entity end as one commit and one **Stale** on every backend, and
`RacingCommitTests` holds all three to it. An entity a commit read without writing it, and an entity it
removes, are covered on Postgres as well, because the comparison that reads them runs inside the same
transaction as the write. In process, every commit of one memory takes the turn whatever entity types it
touches, so commits competing for nothing still wait for each other; the turn belongs to the memory, so
two memories built over one File directory hold two turns and can still overlap.
