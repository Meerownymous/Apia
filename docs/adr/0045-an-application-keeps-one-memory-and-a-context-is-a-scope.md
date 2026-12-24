---
status: accepted
---

# An application keeps one memory, and a bounded context is a scope over it

Amended by [ADR-0051](0051-a-memory-scopes-itself-and-takes-its-warps-along.md): the memory scopes itself, `memory.Scoped(scopes)`.

## Decision

An application composes one memory whose blueprints name all its entities. A bounded context is a `ScopedMemory` over
that memory. Its scopes let the context's use cases save and remove their own entities and read every other one.

```csharp
public sealed class SocialGraphScopes() : ScopesEnvelope(
    new ContextScopes(typeof(Follow))
);

new FollowCreation(
    memory.Scoped(new SocialGraphScopes())
        .Memorizing()
);
```

An entity kept in another system gets a store of its own in the one memory
([ADR-0008](0008-four-seams-one-transaction.md)).

## Why

`examples/SocialNetwork` first kept its three contexts in three memories. A follow checked the followed member in the
membership's memory, and the commit left that read unchecked.

One memory puts the member and the follow under one commit. The scope keeps the separation: a use case of the social
graph that saves a member throws `UnauthorizedAccessException`.

## Consequences

- `ContextScopes` answers an `UnrestrictedScope` for each entity of its context.
- For every other entity it answers a `ChangeForbiddingScope`, which allows no save and no removal.
- A scoped read answers as an unscoped one.
- `FollowCreation` reads the member through its branch.
- Amends [ADR-0008](0008-four-seams-one-transaction.md), which gave such an entity a memory of its own.

## Rejected

- One memory for each context: a read of another context is a snapshot that no commit checks.
