---
status: accepted
---

# An identity reaches a backend as an expression

`IIdentities.Identity<T>()` answers the id of an entity of type T as an expression over the entity. Ram and
File compile it. Postgres compiles it too and reads the member out of it, which becomes Marten's document id.

- A member identity, from `IdentityFor<T>` or `With<T>(member)`, answers the member expression itself.
- A hand-written `IIdentity<T>` is answered as a call to it. Postgres treats such a type as
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) describes.

`StoresNotingIdMembers` notes a type's member each time a store of the type is asked for, and a Marten document
policy sets that member as Marten lays the type out.

## Why

The core holds what every backend shares. `IIdMembers` and `IIdentities.NoteIdMembers` had Postgres as their
one user. A condition already reaches a backend as an expression it may translate
([ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md)); an identity does the same.

## Consequences

- `IIdentities` has one method. `IIdMembers`, `IdMembersExcept` and `MemberIdentity` are gone.
- `IIdentity<T>`, the compositions a caller writes, the Postgres tables and every answer of a memory stay.
- A type is answered with the same expression every time. A memory compiles an expression once and keeps it as
  long as the expression lives, so `IIdentities` written from scratch hold their expressions in fields.
- `IIdentities` written from scratch that answer a member expression work on Postgres.
- Amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): the member is read from
  the expression, type by type as the memory first uses it.
- `PostgresMemoryTests` holds that a memory finds and removes what another one saved as the first thing it is
  asked, and that many first reads at once all answer.

## Considered Options

- Postgres keeps each entity in a document of its own, the id beside it, and needs no id member — a condition
  on the id member then scans the table. Real Postgres 16, 50 000 posts: `post.PostId == id` took 12,4 ms
  against 0,29 ms, `ids.Contains(post.PostId)` over 50 ids 13,6 ms against 0,43 ms.
- Each id declared a second time inside the Postgres project — a caller writes every id twice.
- `IIdentity<T>` answering the expression itself — every hand-written identity changes.
- Setting the member on the Marten mapping after asking Marten for it — Marten validates every mapping it knows
  whenever it creates a table, so a mapping still without its member fails the creation of an unrelated table.
