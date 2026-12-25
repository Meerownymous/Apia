# Queries carry their own implementation

Amended by [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md): a warp is made for the `Terms` of its query.

Amended by [ADR-0007](0007-writing-has-its-own-entry.md): a query reads through a recall.

## Decision

A query has the question and an answer that works on every backend. It reads through the memory it is given:
`IAggregateQuery<T>.Results(IMemory)` gives many results, `IProjectionQuery<T>.Result(IMemory)` gives one. A
composition may add a warp for one backend. A use case sees no warp.

## Why

A query without a warp answers by itself. A query names its result, so the build rejects a warp for another result
([ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md)).

## Consequences

- A memory is constructed in one step ([ADR-0003](0003-memory-is-constructed.md)).
- A query reads through the memory it was asked through. A branch's staged changes and a scope reach inside it.
- A scope holds for warps too ([ADR-0006](0006-scopes-hold-for-warps.md)).
- A query keeps its values private and gives them as `Terms` to its warp. A query without values gives an empty one.
- A registered source once got the unscoped memory (#12). That leak is gone with the registry.
- The contract suite compares each query with and without its warp on every backend.
- The test project asserts that only a memory or a warp names a query.

## Rejected

- A registry of query implementations: a forgotten registration fails at runtime.
