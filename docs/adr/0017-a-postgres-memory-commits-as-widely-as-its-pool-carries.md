---
status: accepted
---

# A Postgres memory commits as widely as its pool carries

A Postgres memory is composed with an `IGuard`, a turn its commits take, as wide as the composition
chooses. The turn wraps each attempt inside the patience of ADR-0010, so a refused commit gives it back
while it asks whether its reads still stand.

## Why

A transaction holds a connection. Once more commits run than the pool has connections, refused ones
queue for a connection and throughput collapses. Pool of 40, 64 units of work:

| Turn width | Commits a second |
| --- | --- |
| 64, unbounded | 23,9 |
| 40, the pool | 1 672 |
| 20, half the pool | 1 808 |

## Consequences

- A turn wider than the pool collapses; the README names the bound. The best width depends on the
  workload.
- Reads stay outside the turn (ADR-0012).
- `PostgresMemoryTests` holds that a turn of two runs at most two transactions at once.

## Considered Options

- Longer waits between attempts — 9,1 commits a second.
- Size the turn from the connection string — the best width differs from the pool size. Amended by
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): a memory composed from a
  connection string chooses both.
