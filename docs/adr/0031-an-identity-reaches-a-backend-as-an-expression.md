---
status: accepted
---

# An identity reaches a backend as an expression

`IIdentities.Identity<T>()` answers the id of an entity as an `EntityId<T>`: an expression over the entity and the
function that gives the id. Every backend calls the function. Postgres also reads the member out of the expression,
which becomes Marten's document id.

- A member identity, from `EntityIdentities<T>` or `With<T>(member)`, answers the member expression itself and the
  function it compiles of it, once.
- A hand-written `IIdentity<T>` is answered as a call to it, and as its own function. Postgres treats such a type as
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) describes.

`IdMemberNotingChangeStagingStores` notes a type's member each time a store of the type is asked for, and a Marten document
policy sets that member as Marten lays the type out.

## Why

The core holds what every backend shares. `IIdMembers` and `IIdentities.NoteIdMembers` had Postgres as their
one user. A condition already reaches a backend as an expression it may translate
([ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md)); an identity does the same.

## Consequences

- `IIdentities` has one method. `IIdMembers`, `IdMembersExcept` and `MemberIdentity` are gone.
- `IIdentity<T>`, the compositions a caller writes, the Postgres tables and the answers of a memory stay.
- The answer for an entity holds as long as the identities do, and they compile it once. A memory asks them once for
  each entity.
- Marten learns a type at its first use, so whatever Marten has to say about a type is said then.
- Amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): the member is read from
  the expression, type by type as the memory first uses it.
- `PostgresMemoryTests` holds that a condition on the id member reads the primary key, that a memory finds and
  removes what another one saved as the first thing it is asked, and that many first reads at once all answer.

## Measured

Against 5c1c210: Release, Postgres 16 in Docker on macOS, 5 000 and 50 000 posts, median of five runs.

- Postgres holds every figure within 7 %. At 50 000 posts `post.PostId == id` takes 0,30 ms (before: 0,29),
  `ids.Contains(post.PostId)` over 50 ids 0,43 ms (before: 0,44).
- Ram saves 50 000 posts in one commit in 21 ms (before: 32), asking the identities once. Its read-then-save
  commits, 64 at once, run at 179 000 a second (before: 197 000), with runs spread from 166 000 to 241 000.
- File holds within the spread of its runs.

## Considered Options

- Postgres keeps each entity in a document of its own, the id beside it, and needs no id member — a condition
  on the id member then scans the table. Real Postgres 16, 50 000 posts: `post.PostId == id` took 12,4 ms
  against 0,29 ms, `ids.Contains(post.PostId)` over 50 ids 13,6 ms against 0,43 ms.
- Each id declared a second time inside the Postgres project — a caller writes every id twice.
- `IIdentity<T>` answering the expression itself — every hand-written identity changes.
- Setting the member on the Marten mapping after asking Marten for it — Marten validates every mapping it knows
  whenever it creates a table, so a mapping still without its member fails the creation of an unrelated table.
