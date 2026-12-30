---
status: accepted
---

# A backend gets an identity as an expression

Amended by [ADR-0043](0043-an-index-stands-in-the-blueprint-beside-the-id.md): `IIdentity<T>` returns its expression
itself.

## Decision

`IIdentities.Identity<T>()` returns the id of an entity as an `EntityId<T>`: an expression over the entity, and the
function that returns the id. Every backend calls the function. Postgres also reads the member from the expression and
makes it Marten's document id.

- An identity made of a member returns its member expression.
- For a hand-written `IIdentity<T>`, the expression is a call to it. Postgres treats it as
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) describes.

## Why

The core should only contain what every backend needs. Only Postgres used `IIdMembers` and `IIdentities.NoteIdMembers`.
A backend already gets a condition as an expression
([ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md)).

## Consequences

- `IIdentities` has one method. `IIdMembers`, `IdMembersExcept` and `MemberIdentity` are gone.
- The identities compile the function once. A memory asks them once for each entity.
- Marten gets to know an entity when it is first used, and `MemberNotingStagingStores` notes the member then.
- This amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md).

## Rejected

- Postgres stores the id next to each document and needs no id member: a condition on the id would scan the table.
- Declare each id again inside the Postgres project: a caller would write every id twice.
- `IIdentity<T>` returns the expression itself: every hand-written identity would have to change.
- Set the member on the Marten mapping afterwards: Marten validates every mapping whenever it creates a table, so an
  unrelated table would fail.

## Measured

Against 5c1c210: Release, Postgres 16 in Docker on macOS, 5 000 and 50 000 posts, median of five runs.

| At 50 000 posts | Before | After | Id next to the document |
| --- | --- | --- | --- |
| `post.PostId == id` | 0,29 ms | 0,30 ms | 12,4 ms |
| `ids.Contains(post.PostId)`, 50 ids | 0,44 ms | 0,43 ms | 13,6 ms |

- On Postgres, every figure stays within 7 %.
- Ram saves 50 000 posts in one commit in 21 ms (before: 32).
- Ram read-then-save commits, 64 at once: 179 000 a second (before: 197 000), runs from 166 000 to 241 000.
- On File, the difference is within the spread of its runs.
