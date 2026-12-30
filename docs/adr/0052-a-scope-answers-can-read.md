---
status: accepted
---

# A scope has CanRead

## Decision

`IScope<T>` asks three questions in the same form: `CanRead`, `CanWrite` and `CanDelete`. `CanRead` replaces `Includes`.

```csharp
public bool CanRead(Post entity) => entity.AuthorId == authorId;
```

If a scope can't read an entity, a read returns `NotFound`. `Condition()` states the rule of `CanRead`.

## Why

`Includes` was next to two questions that begin with `Can`, so it looked like something different. The name didn't say
what an entity is included for. A reader thought it had to pass before `CanWrite`, but the three are independent.

## Consequences

- Every scope renames one member.
- `IsInScope` keeps its name.
- The rules use `scope.CanRead(post)` as their example of a bool that states a fact.

## Rejected

- **`IsVisible`.** It matches `NotFound`, but it breaks the form of the other two.
- **Keeping `Includes`.** It is a natural verb for a scope, but it hid that the question is about reading.
