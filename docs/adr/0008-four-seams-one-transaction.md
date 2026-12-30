---
status: accepted
---

# A memory has four seams, no write seam, and one transaction

Amended by [ADR-0075](0075-a-store-keeps-entities-and-no-rule-of-the-domain.md): a store contains no rule of the domain.

Amended by [ADR-0045](0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md): an entity in another system has
a store in the one memory.

## Decision

You can replace four parts: the backend of the whole memory, the store of one entity, a query through a warp, and the
scope. A use case only saves. All stores of a memory commit in the memory's one transaction. An entity that belongs in
another system gets its own store in the memory.

Blob content may be in an object store. Apia uploads it before the commit and makes it visible when the commit succeeds.

## Why

With one transaction, a commit is all or nothing, even if you replace a store. With one way to write, a use case has
nothing to choose.

## Consequences

- This promise is limited to what one database primary can do.
- A hot counter is a projection over facts, and a warp counts them.
- An application has one memory, and a bounded context is a scope over it
  ([ADR-0045](0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md)).

## Rejected

- A write seam for hot counters (increments, escrow, commutative operations): use cases would have to choose between two
  ways to write.
- Stores of one memory across several systems: half of a commit could succeed, and the use case wouldn't notice.
- Commits across shards or regions: they need distributed consensus.
