---
status: accepted
---

# A commit protects query decisions by comparing answers

A commit used to protect only what its branch read by id. A use case that counted 99 bookings for 100
seats and then booked one more committed even if another branch had done the same in the meantime. The
same gap let two branches each find a username free and both take it. We decided that a commit goes
stale whenever a query the branch asked would now answer differently. The mechanism is answer
comparison: the branch remembers each question it asked through its memory (every aggregate, every
projection, every raw `All` or `Matching` read) together with the answer it got. At commit it asks again
on the same path, override included, and compares. In the literature this is value-based validation at
query granularity. SQL Server Hekaton re-runs its scan set at commit in the same way. Sources and the
full comparison are in docs/research/query-read-conflict-detection.md.

The comparison is sound only within eight guardrails, and they are part of this decision:

1. **One step.** Asking again, comparing and writing form one atomic step.
2. **Own changes frozen.** Asking again sees the branch's own staged changes as they were when the question
   was first asked. Otherwise a branch that counts and then books goes stale against itself.
3. **Canonical comparison.** Apia compares answers by a canonical serialisation or a hash of it,
   independent of order unless the query imposes one. Result types need no equality of their own.
   Queries must be deterministic.
4. **Only affected queries.** Each entity type has a commit counter. A question is asked again only when
   one of the types its query declares has been written since.
5. **Stale names the query.** Stale carries a second kind of entry that names the query.
6. **Postgres overrides.** On Postgres, an override that is asked again runs inside the commit
   transaction.
7. **Locks follow reads.** Reads by id and fresh ids take no lock of their own. Only query decisions
   lock, and only the entity types their queries declare, in a fixed order. How the commit holds its
   comparison and its write together is the medium's, and ADR-0009 amends this guardrail with what that
   turned out to be: conditional writes per entity are not available on Marten.
8. **Two stages.** Questions are asked again before the lock. Inside it, only commit counters are
   compared.

## Considered Options

- **Delegate to PostgreSQL SERIALIZABLE.** Rejected as the mechanism: it exists only on Postgres, so RAM
  and File would behave differently (ADR-0005). It would also hold a transaction open for the whole
  branch, and its reads can fail. It remains a possible way to implement the short commit section on
  Postgres.
- **Predicate validation**: test the entities other branches wrote against the remembered conditions.
  Rejected for now: it cannot see what a hand-written override read. It is kept as a later optimisation
  for large raw scans.
- **Leave it to modelling**: put every rule on one entity read by id. Rejected as the only protection:
  naive code would be silently wrong. It stays the recommended modelling for hot invariants.

## Consequences

Commits that compete for the same entity types run one after another. A commit costs as much as the
questions it has to ask again. Query authors must write deterministic queries. Commits that read only by
id or create fresh ids take no lock, and that keeps hot paths such as likes, posts and follows cheap.
