# Queries carry their own implementation

A query holds the question and a storage-agnostic answer that reads through the memory it is handed: `IAggregateQuery<T>.Results(IMemory)` for many results, `IProjectionQuery<T>.Result(IMemory)` for one. The composition may add a backend-specific warp, chosen at composition time and invisible to a use case.

## Why

With a registry, a forgotten registration fails at runtime. A missing warp falls back to the query's own implementation. A query states its result type, so the build rejects a mismatched pair ([ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md)).

## Consequences

- Memory construction becomes one step (ADR-0003). A query reads through the memory it was asked through, so a branch's overlay and a scope reach inside it. A scope holds for warps as well ([ADR-0006](0006-scopes-hold-for-warps.md)).
- A query keeps its values private and hands them as its `Terms` to a warp made for them; a warp of a query without values is made for the query itself. A query is a class wearing its envelope, and a record is pure data. Amended by [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md), where a warp received the query object and a query nested an envelope that handed its values over.
- The #12 leak, a registered source handed the unscoped memory, is gone with the registry.
- The contract suite compares each query with and without its warp on every backend and asserts scopes inside a query's own implementation. The test project asserts that published members take only typed values and that only a memory or a warp names a query.
