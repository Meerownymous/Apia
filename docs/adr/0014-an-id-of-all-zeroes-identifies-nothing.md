---
status: accepted
---

# An id of all zeroes is refused

## Decision

Every backend refuses an entity whose id is all zeroes. `IdVerifyingIdentity` refuses it when a branch stages the
entity, so the save fails. The `InvalidOperationException` names the entity and the reason.

## Why

If a document has an empty `Guid` as its id, Marten stores it under a new id that it makes up. So Postgres answered
`NotFound`, while Ram and File found the entity. Marten's configuration belongs to the use case
([ADR-0033](0033-a-memory-is-composed-of-blueprints.md)). So Apia refuses the id everywhere.

## Consequences

- A save with a default id fails on every backend. So does one with an id that is counted up from zero.
- `Branch_Save_Fails_WhenAnEntitysIdIdentifiesNothing` checks this on every backend.
- If you remove an id of all zeroes, nothing is removed, and no commit mentions it.
- An id is whatever the entity's identity reads from the entity. Apia never assigns one.
