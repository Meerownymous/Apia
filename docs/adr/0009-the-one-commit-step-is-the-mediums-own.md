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
  database refuses one of two commits whose reads and writes cannot be ordered. A refusal names nothing,
  so the branch's reads are asked once more in a transaction of their own to find which of them the
  winning commit moved. That a refusal means **Stale** is amended by
  [ADR-0010](0010-a-refusal-is-asked-about.md): the database also refuses commits that
  contradict nothing, and those are tried again.

The branch's own session stays outside that transaction, so reading through a branch holds nothing open.
Guardrail 1 of ADR-0004 is what this implements; guardrail 7 of the same ADR is amended by it, because
reads by id are no longer checked by conditional writes per entity.

Two further decisions follow from ADR-0005, because the step alone left differences a use case could
observe between backends:

- **Reads take the turn.** In process a commit writes one entity type after another, so a read falling
  between two of those writes answered from half a commit — one type already changed, another not. On
  Postgres the commit's transaction never allowed that. Reads of a Ram or File memory therefore take the
  same turn its commits take, and a read waits for a running commit. The comparison inside a commit goes
  to the stores underneath the turn, because the commit already holds it.
- **A File turn belongs to the directory.** A turn held by the memory left two memories over one
  directory, and two processes over it, committing over each other. Two Ram memories cannot share
  entities at all and two Postgres memories are ordered by the database, so File was alone in this. Its
  turn is now a lock file beside the entities as well as a semaphore. The operating system drops the
  handle when a process ends, so a process that died holding the turn leaves none behind.

Publishing every entity type together is what makes the File commit all or nothing across types, which
ADR-0005 also required: each type is serialised into a file beside its own, the moves are recorded, and
only then made. A run that finds a record finishes it before reading anything.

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
transaction as the write. `CommitVisibilityTests` holds every backend to answering a read from a whole
commit or none of it.

What this costs is paid in process. Every commit of a Ram or File memory takes the turn whatever entity
types it touches, so commits competing for nothing wait for each other. Postgres has them wait for
nothing. That difference is throughput, and every backend still gives a use case the same answer, which
is where ADR-0005 draws its line. Reads waited on that same turn here, and on File a read now takes the
publication's own turn, which is the only part of a commit it has to wait for, and which every other
read holds with it — see [ADR-0012](0012-a-read-waits-for-a-publication.md). On File a read still opens
a lock file, which is the price of a turn that spans more than this process.

On Ram the turn is held exclusively for the length of what a read copies, so a commit beside a reader
of a whole entity type waits behind that copy. Measured with one committer and one reader released
together over three seconds, Debug build, a commit keeps 0,33× to 0,38× of its idle rate — the same
share over 5 000 stored entities and over 200 000, because the turn alternates between an asker that
wants microseconds and one that wants milliseconds. What grows with the stored count is the wait of a
single commit: 2,66 ms over 5 000 entities, 3,33 ms over 50 000 and 49,93 ms over 200 000. The reader
keeps 0,84× to 0,94× of its own idle rate, so the writer pays for both. A commit therefore waits for
how much another entity type's worth of data someone else reads, and how often, which is a bound this
decision names nowhere else. Whether a read of a whole type takes the turn at all is open: issue #75
carries the question, the four candidates and this measurement.

ADR-0017 gave the Postgres step a turn of its own, as wide as the connection pool carries. Nobody waits
for another commit's transaction there still; what waits is the transaction that would have no
connection to run on.
