---
status: accepted
---

# Four seams, no write seam, one memory one transaction

Amended by [ADR-0075](0075-a-store-keeps-entities-and-no-rule-of-the-domain.md): a store keeps no rule of the domain.

Amended by [ADR-0045](0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md): an entity kept in another
system has a store in the one memory.

## Decision

Four parts are replaceable: the backend of the whole memory, the store of one entity, a query through a warp,
and the scope. A use case only saves. Every store of a memory commits in the memory's one transaction. An entity
that belongs in another system gets a store of its own in the memory.

Blob content may be in an object store. Apia uploads it before the commit and reveals it when the commit succeeds.

## Why

One transaction keeps a commit all-or-nothing, with a replaced store too. One way to write leaves a use case no
choice to make.

## Consequences

- The promise holds up to what one database primary can do.
- A hot counter is a projection over facts. A warp counts the facts.
- An application keeps one memory, and a bounded context is a scope over it
  ([ADR-0045](0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md)).

## Rejected

- A write seam for hot counters (increments, escrow, commutative operations): a second way to write that use cases
  must choose.
- Stores of one memory across several systems: a commit could half succeed, unseen by the use case.
- Commits across shards or regions: they need distributed consensus.
