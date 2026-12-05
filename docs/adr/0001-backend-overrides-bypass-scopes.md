---
status: superseded by ADR-0006
---

> Superseded by [ADR-0006](0006-scopes-hold-for-overrides.md). Kept until the code that cites it changes, then deleted.

# Backend query warps bypass scopes

A query's own implementation reads through `IVault<T>`, where `ScopedVault` enforces every `IScope` of the memory. A backend warp, such as hand-written SQL on Postgres, reads past every scope, and its author applies the equivalent filter.

`ScopeMemory` holds warps of its own. Handed the composition's collection, it keeps the warps answering; handed an empty one, every query answers through its own implementation inside the scope. Either way the warp receives the scoped memory and decides itself whether to read through it.

## Considered Options

- Pass the scope to the warp as an `Expression` — the signature cannot say which types need a scope.
- Forbid warps for scoped types — the composition cannot see which types a query reads.
- Let a query declare the types it touches — costs a member on every query.

## Consequences

- A warp on scope-protected entities is a security decision. `ScopeMemory` is documented as an incomplete boundary.
- The second leak, a registered source handed the unscoped memory, closes with the registry (ADR-0002).
