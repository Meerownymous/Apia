---
status: accepted
---

# A scope carries what it decides by

A scope takes the value it decides by, such as the signed-in user's id, in its constructor:
`new AuthorScope(authorId)` is an `IScope<Post>`. A `ScopedMemory` takes scopes alone.

## Why

Every scope type carried a type parameter for that value, and every one of them handed the value on. The scopes of one
memory shared that type, so a rule by owner id and a rule by tenant name took a record holding both.

## Consequences

- Scopes that decide by values of different types stand in one memory.
- Scopes are composed for each signed-in user, beside the `ScopedMemory` that was composed for each before.
- Reads and commits behind a scope measure the same as before on Ram, File and Postgres. A rule that compiles an
  expression compiles it for each user, so `OwnerScope` has its expression interpreted: a use case's first read by id
  takes under 4 µs on Ram where it took 21.
- A scope that decides by what the memory holds, such as the teams of a manager, is handed the answer of a query asked on
  the branch the scopes are laid around. The commit protects that answer as it does every other, and it costs no read
  beyond the query.
- A save is held to the entity it replaces as well as to the new one, which a save changing the owner would otherwise
  take over. `IBranch.Id` tells which entity that is. The save reads it where the branch has not, so a thousand blind
  saves behind a scope commit on Postgres in 0.6 s, where a memory without scopes takes 0.02 s; one save costs the
  same within the spread of the measurement.
- A scoped branch refuses every save and removal of an entity no scope covers, so that one left out of a composition is
  refused at the first change. Reading it stays free, and no warp is bypassed for it. An entity that everyone may
  change states so through `UnrestrictedScope<T>`.
- The word Filter leaves the glossary.

## Considered Options

- The value as a parameter of every member, `Includes(entity, filter)` — scopes are composed once and serve every
  user, and the parameter stands in fifteen types.
