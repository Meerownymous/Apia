---
status: accepted
---

# An application keeps one memory, and a bounded context is a scope over it

An application composes one memory whose blueprints name all its entities. A bounded context is a `ScopedMemory`
over that memory whose scopes let the context's use cases save and remove their own entities and read every other
one:

```csharp
public sealed class SocialGraphScopes() : ScopesEnvelope(
    new ContextScopes(typeof(Follow))
);

new FollowCreation(
    new ScopedMemory(memory, new EmptyWarps(), new SocialGraphScopes())
        .Branches()
);
```

An entity kept in another system gets a store of its own in the one memory, and that store commits with the others
([ADR-0008](0008-four-seams-one-transaction.md)). This amends ADR-0008, which gave such an entity a bounded context
with a memory of its own.

## Why

The social network of `examples/SocialNetwork` first kept its three contexts in three memories. A follow then checked
the followed member in the membership's memory, and the commit of the social graph's branch left that read unchecked:
the follow rested on a snapshot, and a later correction had to take it back once the member left. One memory puts the
member and the follow under one commit, which protects the read like every other one. The scope keeps what separate
memories kept: a use case of the social graph that saves a member throws UnauthorizedAccessException.

## How it works

`ContextScopes` is given the entities of its context. For each of them it answers an `UnrestrictedScope`, which
includes every entity and allows every save and removal, since a scoped branch refuses every change to an entity no
scope covers (ADR-0036). For every other entity it answers a `ChangeForbiddingScope` around an `UnrestrictedScope`, which
includes every entity and allows no save and no removal. Its condition is the one of `UnrestrictedScope`, so a scoped
read answers as an unscoped one.

## Consequences

- `examples/SocialNetwork` composes one `RamSocialNetworkMemory`, `FileSocialNetworkMemory` or
  `PostgresSocialNetworkMemory` of one `SocialNetworkBlueprint`; `MembershipScopes`, `SocialGraphScopes` and
  `DiscussionScopes` cut it into its contexts.
- `FollowCreation` takes the branches of the social graph alone and reads the member through its branch;
  `FeedByMember` takes one recall.
- README, Modelling, the glossary and the design rules drop the snapshot of another context's memory and the
  correction that undid a decision resting on it.
