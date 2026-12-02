---
status: accepted
---

# A refusal is asked about, not reported

ADR-0009 made the refusal of a serializable transaction mean **Stale**. Measured against a real
Postgres, that reading is wrong twice over, and a use case could tell the backends apart by it.

Eight commits released together, each saving an entity of its own that no other commit touches, ended
on Ram and File as eight committed and nothing stale. On Postgres the same eight ended as an
`InvalidOperationException` from Npgsql saying its transaction had completed. Two separate facts make
that happen:

- **Serializable isolation refuses transactions that contradict nothing.** Eight inserts of eight
  different entities of one type take the same predicate lock, because Postgres escalates a predicate
  lock on a small table to the relation, and one of them loses it with `40001`. Nothing any branch read
  had moved. ADR-0009's reading had no answer for that case other than to throw, and it did.
- **Marten's own retries hide the refusal.** Npgsql counts `40001` among the transient errors, so
  Marten's default resilience pipeline runs the batch again — on the transaction the database has just
  ended. What reaches the caller is Npgsql objecting to a completed transaction, with the `40001`
  nowhere in the exception chain. Apia does not configure Marten (ADR-0003: a memory is constructed),
  so the store it is handed carries whatever pipeline its caller set, and the default one does this.

We decided that a refused commit is **asked about rather than reported**:

- A read of the branch that another commit has moved makes the commit **Stale**, named as before.
- A refusal that contradicts none of the branch's reads leaves a commit that still stands, and it is
  **tried again**.
- A transaction the database ended is a refusal however it is reported, so Npgsql's complaint about a
  completed transaction counts as one beside the `40001` that caused it.

Trying again is what ADR-0005 asks for. In process a commit waits for its turn and then happens; on
Postgres nobody waits, and the waiting arrives as a refusal instead. Both end the same way, and both
give up after the same patience: thirty seconds, as `DirectoryTurn` already waited for a lock file. A
commit that Postgres keeps refusing while contradicting nothing ends in a `TimeoutException`, which is
what File does when a turn is held too long.

## Consequences

- `PostgresCommitStep` is one attempt and nothing else: it opens the serializable transaction, runs the
  comparison and the write inside it, saves, and lets a refusal leave as an exception. What a refusal
  means is `PatientCommitStep`'s, which decorates it.
- A commit under contention can cost several attempts, each a transaction of its own, and a refusal
  costs one further read of the branch's reads outside any transaction. The throughput of competing
  commits on Postgres is therefore bounded by how often the database refuses, not by a lock.
- Recognising a refusal rests on Npgsql's assembly name for the exception it raises from a completed
  transaction. A narrower signal would need Apia to own the transaction instead of Marten, which
  ADR-0008 keeps on the backend seam and no measurement has yet asked for.
- `RacingCommitTests` drives commits that compete for nothing, beside the two cases that compete for
  one entity. It failed against the reading ADR-0009 gave, with the exception above, on Postgres alone.
- Every memory in the test suite brings a Marten store with a pool of its own, and a stock `postgres:16`
  takes a hundred clients in all. The suite bounds each pool and prunes its idle connections within the
  second, or the racing cases exhaust the database rather than the behaviour under test.
