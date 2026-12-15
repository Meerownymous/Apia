---
status: accepted
---

# An id of all zeroes identifies nothing

Amended by [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): a memory composed from a connection string refuses the id too.

## Decision

An entity whose id is all zeroes is refused on every backend. `IdVerifyingIdentity` refuses it where a branch stages
the entity, so the save fails. The `InvalidOperationException` names the entity and the reason.

## Why

Marten stores a document with an empty `Guid` id under a fresh id of its own. So Postgres answered `NotFound`. Ram
and File read the entity back. Marten's configuration belongs to the use case
([ADR-0003](0003-memory-is-constructed.md)). So Apia refuses the id everywhere.

## Consequences

- A save under a default id, or one counted up from zero, fails on every backend.
- `Branch_Save_Fails_WhenAnEntitysIdIdentifiesNothing` holds every backend to it.
- A removal under an id of all zeroes removes nothing, and no commit names it.
- An id is whatever the entity's identity reads off the entity. Apia assigns none.
