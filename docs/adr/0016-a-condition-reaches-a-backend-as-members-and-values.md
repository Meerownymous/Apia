---
status: accepted
---

# A condition reaches a backend as members and values

This states the condition language ADR-0005 left open. A condition reaches a backend in two steps, in
`ComposedRecall`, for a caller's condition and a scope's alike:

1. **Every value is evaluated.** A piece free of parameters reaches the backend as its value.
2. **The language is read off what is left:** a member of the entity read; `==`, `!=`, `<`, `<=`, `>`,
   `>=`; `&&`, `||`, `!`; `Contains`, `StartsWith`, `EndsWith` over a string with value arguments;
   `Contains` over a collection of values. Any other piece stops the read with a message naming it.

## Why

A real Postgres picked the set. Marten refused `post.Content.Length` and parsed
`new[] {…}.Contains(post.AuthorId)` only as an evaluated array, where Ram and File answered both.

## Consequences

- Values are evaluated once per read.
- A value with a lambda inside, like `ids.First(id => id != Guid.Empty)`, is refused. An author computes
  it before the read.
- `ConditionLanguageTests` pins each refusal to its message on every backend.
- A scope whose rule lies outside the language answers `None` to `IScope.Condition` and leaves
  `Includes` to apply it.

## Considered Options

- Push the translatable part down and sift the rest in process — reads the whole type; left to #79.
