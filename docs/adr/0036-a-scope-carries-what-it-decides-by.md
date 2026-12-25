---
status: accepted
---

# A scope carries what it decides by

Amended by [ADR-0070](0070-a-bundle-lists-its-scopes-flat.md): a class of scopes, `AuthorScopes`, stands where `AuthorScope` stood.

## Decision

A scope takes the value it decides by, such as the signed-in user's id, in its constructor. `new AuthorScope(authorId)`
is an `IScope<Post>`. A `ScopedMemory` takes scopes alone.

## Why

Every scope had a generic parameter for that value and handed the value on. The scopes of one memory shared it. A rule
by owner id and a rule by tenant name took a record holding both.

## Consequences

- Scopes that decide by different values stand in one memory.
- Scopes are composed for each signed-in user.
- `OwnerScopes` has its expression interpreted. A first read by id takes under 4 µs on Ram where it took 21.
- A scope with one rule states it once, as an expression. A check takes 70 ns, and the first one of a fresh scope
  2.5 µs.
- A scope that decides by what the memory holds is given the answer of a query asked on its branch.
- A save is held to the entity it replaces as well as to the new one.
- A thousand blind saves behind a scope commit on Postgres in 0.6 s, 0.02 s without scopes.
- A scoped branch refuses every save and removal of an entity no scope covers. Reading it stays free.
- `UnrestrictedScope<T>` states that everyone may change an entity.

## Rejected

- The value as a parameter of every member, `Includes(entity, filter)`: the parameter stands in fifteen declarations.
