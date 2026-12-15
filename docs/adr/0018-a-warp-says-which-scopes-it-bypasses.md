---
status: superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)
---

# A warp says which scopes it bypasses

Superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md).
Amended by [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md): `Bypasses` asks for the entities a branch's commit rests on.

## Decision

A warp has `Bypasses(IScopes scopes)`. It answers true where the scopes cover an entity that the warp's own
statement reads.

```csharp
public bool Bypasses(IScopes scopes) => scopes.Covers<Post>() || scopes.Covers<Comment>();
```

`IWarps.Bypasses(query, scopes)` asks the query's warp. Where it bypasses a scope, the query answers by itself.

`AnswerVerifyingWarps` is a decorator for tests. It answers every warped question by the query too
and fails where the answers differ. It also fails where a warp bypasses a scope without saying so.

## Why

A warp reads past the entities, where no scope sees its reads. Only the warp knows what its statement reads.

## Consequences

- `IAggregateQuery` and `IProjectionQuery` have their implementation alone.
- `IScopes` has one method, `Scope<T>()`. `Covers<T>()` is a smart on it.
- `AnswerVerifyingWarps` checks a warp only on the data a test reaches.

## Rejected

- A warp lists the entities it reads, and the scope searches the list: the list travelled through every object.
- Every query names its entities ([ADR-0006](0006-scopes-hold-for-warps.md)): the memory can find them itself.
- A source generator: every query partial, one more project.
- Backends give a warp its storage one entity at a time: SQL in a string reaches past any such door.
