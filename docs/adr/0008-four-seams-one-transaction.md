---
status: accepted
---

# A memory has four seams, no write seam, and one transaction

## Decision

You can replace four parts: the backend of the whole memory, the store of one entity, a query through a warp, and the
scope. A use case only saves. All stores of a memory commit in the memory's one transaction. An entity that belongs in
another system gets its own store in the memory.

A store only keeps its entities, and derives nothing from them. A count or any other answer about the domain is a query
over the stored facts.

Blob content may be in an object store. Apia uploads it before the commit and makes it visible when the commit succeeds.

## Why

With one transaction, a commit is all or nothing, even if you replace a store. With one way to write, a use case has
nothing to choose.

If a store kept a count, each rule for it would exist twice. Every like of a post would also change the same row.

## Consequences

- This promise is limited to what one database primary can do.
- A hot counter is a projection over facts, and a warp counts them.
- Each query that counts many facts has to read their index.

## Rejected

- A write seam for hot counters ([commutative writes](../../.out-of-scope/commutative-write.md)): use cases would have
  to choose between two ways to write.
- Stores of one memory across several systems: half of a commit could succeed, and the use case wouldn't notice.
- Commits across shards or regions: they need distributed consensus.
