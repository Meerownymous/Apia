---
status: accepted
---

# A Postgres memory commits as widely as its pool carries

ADR-0009 decided that the one step of a commit is the medium's own, and that Ram and File order their
commits through a turn while Postgres lets the database arbitrate: nobody waits, and the waiting
arrives as a refusal. A measurement of 64 units of work committing at once showed what that costs when
the connection pool is narrower than the work asked of it, so a Postgres memory is now given a turn as
well, and the turn has a width.

A commit on Postgres is a serializable transaction, and a transaction needs a connection for as long as
it runs. Where more units of work commit at once than the pool has connections, a transaction that the
database refuses goes back to a queue it shares with every other commit, and the wait for a connection
is what the commit costs from then on. The measurement, against a stock `postgres:16` holding 100
clients, a pool of 40 and 400 commits of one entity type:

| Commits at once the turn admits | 64 units of work committing, pool of 40 |
|---|---|
| 64, which is no turn at all | 23,9 commits a second |
| 40, as wide as the pool | 1 672 commits a second |
| 20, half the pool | 1 808 commits a second |

The same workload at 32 units of work answers 1 739 commits a second with no turn at all, so the cost
appears where the pool is oversubscribed and nowhere before it. Counting the attempts ruled out the
retry: 400 commits took 551 attempts, and the time sat inside a single attempt, the longest of them
2 523 milliseconds, which is the length of a wait for a connection.

The turn is taken per attempt, inside the patience: `PatientCommitStep` holds
`QueuedCommitStep`, which holds `PostgresCommitStep`. A refused commit therefore gives the turn back
while it asks whether its reads still stand, and another commit passes through meanwhile. The two
orders measured alike, and this one is what ADR-0009 describes: the turn spans the comparison and the
write of one transaction.

The width belongs to the composition, as the directory does for a memory on disk. Apia does not
configure Marten and cannot see the pool Marten was given, and the number that serves a workload is
not the same as the number that serves another: commits of one entity type racing each other do more
work per transaction the wider the turn is, which is why half the pool measured faster than the whole
of it.

## Considered Options

- **Let the database arbitrate, as ADR-0009 decided.** Rejected by the measurement above: it holds
  while the pool carries the work and collapses by seventy times when it does not.
- **Wait longer between attempts.** Rejected by the measurement: a wait doubling to 200 milliseconds
  with the wait drawn from everywhere inside it left 64 units of work at 9,1 commits a second, because
  the attempts were never the cost.
- **Hold one connection per unit of work.** A branch opened a reading session when it was made and
  held it across the commit, so a unit of work needed two connections at the instant it committed.
  Opening that session on the first read and closing it before the commit measured the same, at a pool
  as narrow as the units of work and reads through every one of them: a Marten lightweight session
  holds no connection between commands, so the second connection was never held.
- **Read the pool's size out of the connection string and size the turn by it.** Rejected: Apia does
  not configure Marten, and the number that serves a workload is not the pool's size.
- **Take the turn across every attempt of one commit.** Measured alike. Rejected because a refused
  commit would hold a place in the turn while it asks the database about its reads, which is a question
  ADR-0009 puts outside the commit's own transaction.

## Consequences

`PostgresMemory`, `PostgresBranches` and `PostgresBranch` are each given the turn, and `IGuard` is what
a Postgres memory is composed with alongside its document store. A composition that passes a turn wider
than its pool is the one that collapses, and the README names the bound beside the composition it
appears in.

A memory on Postgres now has a turn its commits take, as the memories in process and on disk do. What
differs is the width: one commit at a time in process and on disk, because that is what makes the step
indivisible there, and as many as the pool carries on Postgres, because the transaction is what makes
it indivisible and the connection is what the transaction needs.

Reads take nothing still. A read on Postgres is invisible to a commit's transaction until that
transaction commits, which is what ADR-0012 decided, and the turn is the commits' alone.

`PostgresBranchTests` holds the composition to the turn: that a commit runs through the turn it was
given, and that sixteen units of work committing through a turn of two never put a third transaction
beside them.
