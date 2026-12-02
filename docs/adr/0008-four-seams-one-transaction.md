---
status: accepted
---

# Four seams, no write seam, one memory one transaction

Apia promises that parts can be replaced at bottlenecks without any use case changing. We fixed which
parts. There are four seams:

- the backend of the whole memory;
- the store of one entity type, composable on every backend, Postgres included;
- a query, through an override;
- the scope.

Writing has no seam: a use case only ever saves. Every store of a memory commits in the memory's one
transaction, so replacing a store cannot quietly break all-or-nothing. A type that belongs in another
system belongs in another bounded context with its own memory. The single exception is blob content. It
may live in an object store, because Apia keeps that commit atomic itself: it uploads the content
invisibly before the commit and makes it visible only when the commit succeeds. The promise holds up to
what one database primary carries.

## Considered Options

- **A write seam**: intent-carrying writes such as increments, escrow or commutative operations, so that
  hot counters do not collide. Rejected: it gives use cases a second way to write and makes them know when
  to choose it. Hot counters are modelled instead as projections over facts, read through an override from
  a sum the store keeps.
- **Stores of one memory spread over several systems.** Rejected: no shared transaction, so a commit could
  half succeed, invisibly to the use case.
- **Commits across shards or regions.** Rejected: that is distributed consensus, which no library promises
  backend-neutrally and cheaply. A large application is several contexts, each scaling on its own.
