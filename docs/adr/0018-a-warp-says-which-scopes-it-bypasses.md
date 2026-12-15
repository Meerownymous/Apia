---
status: superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)
---

# A warp says which scopes it bypasses

A query states its implementation alone, and what it reads is seen while it answers.

A warp reaches the same answer by a shorter way, past the entities, where no scope sees what it reads. So a scope asks
the warp: `Bypasses(IScopes scopes)` answers true where the scopes cover an entity the warp's own statement reads.
What it reads through its recall passes the scopes already, and an aggregate's results are tested one by one
([ADR-0006](0006-scopes-hold-for-warps.md)).

```csharp
public bool Bypasses(IScopes scopes) => scopes.Covers<Post>() || scopes.Covers<Comment>();
```

`IWarps.Bypasses(query, scopes)` asks the query's warp, and where it bypasses one of the scopes, the query answers by
itself. Amended by [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md): the entities `Bypasses` asks for are those a
branch's commit rests on.

`AnswerVerifyingWarps` is a decorator for an application's tests. It answers every warped question by the query's own
implementation as well and fails when the answers differ. For every entity the query reads past the warp's recall, it
covers that entity with a scope, and fails where the warp bypasses it without saying so.

## Why

The warp alone knows what its statement reads, so it answers the question itself. It asks for the entity with a
generic call, and no list of `System.Type` travels through the warps and scopes.

A list of entities on every query restates what its implementation already says, and keeping the two in step was the
author's work on every query.

## Consequences

- `IAggregateQuery` and `IProjectionQuery` carry their implementation alone.
- `IScopes` has the one method `Scope<T>()`; `Covers<T>()` is a smart on it.
- `AnswerVerifyingWarps` checks a warp only on the data a test reaches. A query asked inside another answers by itself
  there.

## Considered Options

- A warp names the types it reads, and the scope searches the list: the first form of this decision. The list was
  carried through every object around the warps.
- Every query names its types (ADR-0006) — the memory can find them itself.
- A source generator reads the types at compile time — a query handing its recall to a smaller object is
  invisible to it, every query must be partial, and the library carries a generator project.
- Backends hand a warp its storage one type at a time — SQL in a string reaches past any such door.
- Name "Boost" — in search engines a boost reorders results. "Speedup" is a ratio.
