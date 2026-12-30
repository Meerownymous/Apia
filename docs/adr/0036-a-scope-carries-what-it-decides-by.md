---
status: accepted
---

# A scope takes the values it decides by

Amended by [ADR-0070](0070-a-bundle-lists-its-scopes-flat.md): a class of scopes, `AuthorScopes`, replaced
`AuthorScope`.

## Decision

A scope takes the value it decides by in its constructor, such as the id of the signed-in user.
`new AuthorScope(authorId)` is an `IScope<Post>`. A `ScopedMemory` only takes scopes.

## Why

Every scope had a generic parameter for that value and passed the value on. All scopes of a memory shared it. For one
rule by owner id and one by tenant name, you needed a record with both.

## Consequences

- One memory can have scopes that decide by different values.
- You compose the scopes for each signed-in user.
- `OwnerScopes` has its expression interpreted. On Ram, a first read by id takes under 4 µs, down from 21.
- A scope with one rule states it once, as an expression. A check takes 70 ns, and the first one of a fresh scope 2.5
  µs.
- If a scope decides by what is in the memory, give it the answer of a query asked on its branch.
- A save must be allowed for the new entity and for the one it replaces.
- On Postgres, a thousand blind saves with a scope commit in 0.6 s, and in 0.02 s without.
- If no scope covers an entity, a scoped branch refuses every save and removal of it. You can still read it.
- `UnrestrictedScope<T>` says that everyone may change an entity.

## Rejected

- The value as a parameter of every member, `Includes(entity, filter)`: fifteen declarations would need the parameter.
