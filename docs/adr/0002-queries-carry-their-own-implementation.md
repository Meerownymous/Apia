# Queries carry their own implementation

Amended by [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md): a warp is made for the `Terms` of its query.

Amended by [ADR-0007](0007-writing-has-its-own-entry.md): a query reads through a recall.

## Decision

A query contains a question and the code that answers it on every backend. It reads through the memory it is given:
`IAggregateQuery<T>.Results(IMemory)` returns many results, `IProjectionQuery<T>.Result(IMemory)` returns one. A
composition may add a warp for one backend. A use case never sees a warp.

## Why

If a backend has no warp for a query, the query answers by itself. A query declares the type of its result, so a warp
with another result type doesn't compile ([ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md)).

## Consequences

- A memory is constructed in one step ([ADR-0003](0003-memory-is-constructed.md)).
- A query reads through the memory it is asked on. So it sees the staged changes of a branch, and it respects a scope.
- A scope also applies to warps ([ADR-0006](0006-scopes-hold-for-warps.md)).
- A query keeps its values private and gives them to its warp as `Terms`. A query without values gives an empty one.
- Before, a registered source could get the unscoped memory (#12). Without the registry, that leak is gone.
- The contract suite compares each query with and without its warp on every backend.
- A test makes sure that only a memory or a warp has a query in its signature.

## Rejected

- A registry of query implementations: if you forget a registration, it only fails at runtime.
