---
status: accepted
---

# A scope answers CanRead

## Decision

`IScope<T>` asks three questions in one form: `CanRead`, `CanWrite` and `CanDelete`. `CanRead` stands where
`Includes` stood.

```csharp
public bool CanRead(Post entity) => entity.AuthorId == authorId;
```

An entity that a scope cannot read reads as `NotFound`. `Condition()` states the rule of `CanRead`.

## Why

`Includes` stood beside two questions that begin with `Can` and read as another kind of thing. It left open what an
entity is included for. A reader took it for a gate ahead of `CanWrite`, and the three are independent.

## Consequences

- Every scope renames one member.
- `IsInScope` keeps its name.
- The rules show `scope.CanRead(post)` as the bool that states a fact.

## Rejected

- **`IsVisible`.** It matches `NotFound`, and it breaks the form of the other two.
- **`Includes` kept.** It is the scope's own verb, and it hid that reading is asked.
