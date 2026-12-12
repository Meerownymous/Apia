---
status: accepted
---

# A scope that includes every entity leaves a warp answering

`ScopedWarps` asks a warp's `Bypasses` with the scopes that leave an entity out. A scope whose condition is the
constant `true`, such as `UnrestrictedScope` and a `ChangeForbiddingScope` around it, includes every entity, so a warp
that reads past the recall of its entities answers behind it. This amends ADR-0006, whose third and fourth points now
hold for a scope that leaves an entity out.

The warps of an application stand in the `ScopedMemory` of each bounded context:

```csharp
new ScopedMemory(memory, new PostgresSocialNetworkWarps(connection, schema), new SocialGraphScopes())
```

## Why

`ContextScopes` covers every entity of the memory (ADR-0045). A warp that asks `scopes.Covers<Follow>()` in its
`Bypasses` found its entity covered in every context, so the follower count of `examples/SocialNetwork` answered
through its query inside the social graph although the scope hid nothing from it.

A `ScopedMemory` hands each query to its inner memory wrapped in the scoped recall, so a warp of the inner memory never
recognises the query it would answer. Warps handed to `PostgresMemory` (ADR-0044) answer an unscoped memory; behind a
context they stay silent, and the context's `ScopedMemory` takes them.

## Consequences

- `examples/SocialNetwork` answers its feed, its like count and its follower count through Postgres warps inside the
  discussion and the social graph, and its tests hold each answer to the query's own through `AnswerVerifyingWarps`.
- A scope that leaves an entity out still keeps a bypassing warp from answering, as ADR-0006 decided.
