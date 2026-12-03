---
status: accepted
---

# Scopes hold for overrides, and queries name the types they read

ADR-0001 accepted that a backend override, such as hand-written SQL, reads past every scope. ADR-0005
makes behavioural equivalence a promise, and a seam is a place where a part is replaced without any use
case noticing. An override that leaks entities a scope excludes breaks both. We therefore decided that a
scope holds for overrides:

- An aggregate override's results pass through the scope's inclusion rule before the use case sees them.
  The override is offered the scope's condition as an optimisation, never as an obligation.
- A projection override returns a computed value that cannot be filtered. So a projection whose read
  types include a scoped type does not use its override inside that scope. It answers through its own
  implementation, which reads through the scoped vaults.

This needs every query to name the entity types it reads. A query that answers itself is handed a
memory that exposes only the vaults it named, and reading any other type fails, naming the query and the
type. An undeclared read is therefore an error the RAM test raises before production sees it. The declared
types also give ADR-0004 its fast path and its lock set.

## Considered Options

- **ADR-0001's position, now dropped.** Overrides bypass scopes, and the override's author applies the
  equivalent filter. We dropped it because a forgotten filter is a silent data leak, and because the
  same query then answers differently with and without an override.
- **Pass the scope to the override as an expression it must apply.** Rejected for the reason ADR-0001
  gave: it is discipline wearing a type.
- **Let a query declare the types it touches**, which ADR-0001 rejected because "it costs a member on every
  query object". Adopted now. Enforcement turns the declaration from discipline into a checked fact, and
  behavioural equivalence outweighs the cost of the member.

## Consequences

Every query gains a member. A scoped memory becomes a complete boundary and is documented as one.
ADR-0001 is deleted when the code that cites it changes (#45, #12).
