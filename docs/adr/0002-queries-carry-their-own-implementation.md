# Queries carry their own implementation

A query holds the question and a storage-agnostic answer that reads through the memory it is handed: `IAggregateQuery<T>.Results(IMemory)` for many results, `IProjectionQuery<T>.Result(IMemory)` for one. The composition may add a backend-specific override, chosen at composition time and invisible to a use case.

## Why

With a registry, a forgotten registration fails at runtime. A missing override falls back to the query's own implementation. A query states its result type, so the compiler rejects a mismatched pair.

## Consequences

- Memory construction becomes one step (ADR-0003). A query reads through the memory it was asked through, so a branch's overlay and a scope reach inside it. A scope holds for overrides as well ([ADR-0006](0006-scopes-hold-for-overrides.md)).
- An override receives the query object, so a query's values are readable from outside. The example queries are records, and the design rules name the query as the one shape carrying values and behaviour.
- The #12 leak, a registered source handed the unscoped memory, is gone with the registry.
- The contract suite compares each query with and without its override on every backend and asserts scopes inside a query's own implementation. The test project asserts that published members take only typed values and that only a memory or an override names a query.
