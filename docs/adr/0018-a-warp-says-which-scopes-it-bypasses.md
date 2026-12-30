---
status: superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)
---

# A warp says which scopes it bypasses

Superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md).
Amended by [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md): `Bypasses` asks for the entities that a
branch's commit relies on.

## Decision

A warp has `Bypasses(IScopes scopes)`. It returns true if the scopes cover an entity that the warp's own statement
reads.

```csharp
public bool Bypasses(IScopes scopes) => scopes.Covers<Post>() || scopes.Covers<Comment>();
```

`IWarps.Bypasses(query, scopes)` asks the warp of the query. If the warp bypasses a scope, the query answers by itself.

`AnswerVerifyingWarps` is a decorator for tests. Whenever a warp answers a question, it asks the query too, and fails if
the answers differ. It also fails if a warp bypasses a scope without saying so.

## Why

A warp reads directly from the storage, where no scope sees its reads. Only the warp knows what its statement reads.

## Consequences

- `IAggregateQuery` and `IProjectionQuery` only contain their implementation.
- `IScopes` has one method, `Scope<T>()`. `Covers<T>()` is a smart on it.
- `AnswerVerifyingWarps` only checks a warp on the data that a test uses.

## Rejected

- A warp lists the entities it reads, and the scope searches the list: the list would pass through every object.
- Every query names its entities ([ADR-0006](0006-scopes-hold-for-warps.md)): the memory can find them itself.
- A source generator: every query would have to be partial, and we would need one more project.
- Backends give a warp access to one entity at a time: SQL in a string can still read everything.
