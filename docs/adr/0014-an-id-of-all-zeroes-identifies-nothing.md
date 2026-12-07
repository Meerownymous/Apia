---
status: accepted
---

# An id of all zeroes identifies nothing

An entity whose id is all zeroes is refused on every backend. `GivenIdentity` refuses it where a staged
entity's id is read, while a commit resolves its changes, so the commit fails before any store
is written. The `InvalidOperationException` names the entity type and the reason.

## Why

Marten stores a document with an empty `Guid` id under a fresh id of its own, so Postgres answered
`NotFound` where Ram and File read the entity back. Marten's configuration is the use case's (ADR-0003),
so Apia closes the divergence by refusing the id everywhere. Amended by
[ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): a memory composed from a
connection string configures Marten from the identities, and refuses the id there too.

## Consequences

- A use case saving under a default id, or one counted up from zero, fails on every backend.
- `Branch_Commit_Fails_WhenAnEntitysIdIdentifiesNothing` pins it on every backend.
- An id is still whatever the type's identity reads off the entity. Apia assigns none.
