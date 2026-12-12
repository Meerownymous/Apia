---
status: accepted
---

# Four seams, no write seam, one memory one transaction

Parts are replaceable at four seams: the backend of the whole memory; the store of one entity type, composable on every backend; a query, through an override; the scope. A use case only saves. Every store of a memory commits in the memory's one transaction, so a replaced store keeps all-or-nothing. A type that belongs in another system gets a store of its own in the memory.

Blob content may live in an object store: Apia uploads it invisibly before the commit and reveals it when the commit succeeds. The promise holds up to what one database primary carries.

## Considered Options

- A write seam (increments, escrow, commutative operations) for hot counters — a second way to write that use cases must choose. Hot counters are projections over facts, answered by an override from a sum the store keeps.
- Stores of one memory across several systems — a commit could half succeed, unseen by the use case.
- Commits across shards or regions — distributed consensus. A large application is several contexts, each scaling on its own.

[ADR-0045](0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md) keeps one memory for the whole
application and makes a bounded context a scope over it.
