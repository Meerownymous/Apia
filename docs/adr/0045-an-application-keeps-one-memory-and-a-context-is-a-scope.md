---
status: accepted
---

# An application keeps one memory, and a bounded context is a scope over it

## Decision

An application composes one memory whose blueprints name all its entities. A bounded context is that memory with scopes:
`memory.Scoped(scopes)`. Its scopes let the use cases of the context save and remove their own entities and read all
others.

```csharp
public sealed class SocialGraphScopes() : ScopesEnvelope(
    new ContextScopes(typeof(Follow))
);

new FollowCreation(
    memory.Scoped(new SocialGraphScopes())
        .Memorizing()
);
```

If an entity is kept in another system, it gets its own store in the one memory
([ADR-0008](0008-four-seams-one-transaction.md)).

## Why

Suppose each of the three contexts of `examples/SocialNetwork` had its own memory. When a member follows another, the
use case would look up the followed member in the memory of the membership. The commit wouldn't check that read.

With one memory, one commit covers both the member and the follow. The scope keeps the contexts apart: if a use case of
the social graph saves a member, it throws `UnauthorizedAccessException`.

## Consequences

- `ContextScopes` gives an `UnrestrictedScope` for each entity of its context.
- For every other entity it gives a `ChangeForbiddingScope`, which allows no save and no removal.
- A scoped read gives the same answer as an unscoped one.
- `FollowCreation` reads the member through its branch.

## Rejected

- One memory for each context: a read from another context is a snapshot that no commit checks.
