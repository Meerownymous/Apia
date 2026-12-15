---
status: accepted
---

# An identity reaches a backend as an expression

Amended by [ADR-0043](0043-an-index-stands-in-the-blueprint-beside-the-id.md): `IIdentity<T>` answers its expression
itself.

## Decision

`IIdentities.Identity<T>()` answers the id of an entity as an `EntityId<T>`: an expression over the entity, and the
function that gives the id. Every backend calls the function. Postgres also reads the member out of the expression and
makes it Marten's document id.

- A member identity answers its member expression.
- A hand-written `IIdentity<T>` is answered as a call to it. Postgres treats it as
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) describes.

## Why

The core holds what every backend shares. `IIdMembers` and `IIdentities.NoteIdMembers` had Postgres as their one user.
A condition already reaches a backend as an expression
([ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md)).

## Consequences

- `IIdentities` has one method. `IIdMembers`, `IdMembersExcept` and `MemberIdentity` are gone.
- The identities compile the function once. A memory asks them once for each entity.
- Marten learns an entity at its first use, and `IdMemberNotingChangeStagingStores` notes the member then.
- Amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md).

## Rejected

- Postgres keeps the id beside each document and needs no id member: a condition on the id scans the table.
- Each id declared again inside the Postgres project: a caller writes every id twice.
- `IIdentity<T>` answering the expression itself: every hand-written identity changes.
- The member set on the Marten mapping afterwards: Marten validates every mapping at each table creation, so an
  unrelated table fails.

## Measured

Against 5c1c210: Release, Postgres 16 in Docker on macOS, 5 000 and 50 000 posts, median of five runs.

| At 50 000 posts | Before | After | Id beside the document |
| --- | --- | --- | --- |
| `post.PostId == id` | 0,29 ms | 0,30 ms | 12,4 ms |
| `ids.Contains(post.PostId)`, 50 ids | 0,44 ms | 0,43 ms | 13,6 ms |

- Postgres holds every figure within 7 %.
- Ram saves 50 000 posts in one commit in 21 ms (before: 32).
- Ram read-then-save commits, 64 at once: 179 000 a second (before: 197 000), runs from 166 000 to 241 000.
- File holds within the spread of its runs.
