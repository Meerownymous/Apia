---
status: accepted
---

# Queries carry their own implementation

## Decision

A query contains a question and the code that answers it on every backend. It reads through the recall it is given:
`IAggregateQuery<T>.Results(IRecall)` returns many results, `IProjectionQuery<T>.Result(IRecall)` returns one. A
composition may add a warp for one backend. A use case never sees a warp.

## Why

If a backend has no warp for a query, the query answers by itself. A query declares the type of its result, so a warp
with another result type doesn't compile ([ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md)).

## Consequences

- A query sees the staged changes of the branch it is asked on, and it respects a scope.
- A scope also applies to warps ([ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)).
- The contract suite compares each query with and without its warp on every backend.
- A test makes sure that only a memory or a warp has a query in its signature.

## Rejected

- A registry of query implementations: if you forget a registration, it only fails at runtime. A registered source could
  also get the memory without its scope (#12).
