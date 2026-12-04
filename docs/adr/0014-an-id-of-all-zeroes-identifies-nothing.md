---
status: accepted
---

# An id of all zeroes identifies nothing

A load harness saved fifty thousand posts whose ids were derived from their index, so the first of them
was saved under `Guid.Empty`. In RAM and in a file it was stored under that id and read back by it. On
Postgres the point read answered `NotFound` while `All()` still counted all fifty thousand: Marten
stores a document whose `Guid` id is empty under a fresh id of its own making, so the entity was there
under an id the use case had never seen. One use case, two answers — the defect ADR-0005 calls a
defect.

Which answer is the right one cannot be settled in Apia's favour on Postgres. Marten's own identity
assignment is what overwrites an empty id, and ADR-0003 and the composition of `PostgresMemory` leave
the document store to the use case: Apia does not configure Marten, so it cannot take that assignment
away. We decided the other way instead, and refused the id everywhere:

- An entity whose id is all zeroes is turned away. `GivenIdentity` refuses it the way it refuses a
  type no identity was given for, with a message naming the entity type and saying why.
- It is refused where the id of a staged entity is read, which is the one place every backend reads it
  through, so no backend is left able to store one.
- The refusal lands while a commit resolves its changes, before any store is written — the same place
  an entity no identity was given for throws, so a commit that holds one writes nothing at all.

## Considered Options

- **Keep the id and make Postgres store it.** Rejected: it means telling Marten which id strategy to
  use for every stored type, and the document store is the use case's to configure.
- **Keep the id and read the entity back by the id Marten assigned.** Rejected: the id a use case saved
  an entity under would no longer be the id it reads it by, on one backend only, which is a larger
  divergence than the one being closed.
- **Leave it as a documented limit.** Rejected by ADR-0005: a difference a use case can observe is a
  defect, never a documented limit.

## Consequences

A use case that saved an entity under an empty id — a default-constructed id, or one derived from a
counter starting at zero — now fails on every backend where it used to pass in RAM and from a file. The
failure is an `InvalidOperationException` at commit, carrying the entity type and the reason. The
contract suite pins it on every backend: `Branch_Commit_Fails_WhenAnEntitysIdIdentifiesNothing`.

Nothing else about identity changes: an id is still whatever the identity given for the type reads off
the entity, and Apia still assigns none.
