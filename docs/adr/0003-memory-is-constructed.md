# Memory is constructed

A memory is built in one step by its constructor from two immutable collections: the identities of the stored types and the backend overrides. The collections grow fluently through the decorators `IdentitiesWith`, `OverridesWithAggregate`, `OverridesWithProjection` and `ScopesWith`, each reached through a `With` extension on `IdentitySmarts`, `OverrideSmarts` or `ScopeSmarts`. Identities also come as a list, one `IdentitiesOfType<T>` per type ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).

## Why

A generic `With` method carries the constraint tying a query to its result type, so supplying an override is compile-time checked. A constructor cannot carry that constraint.

## Consequences

- Identities are backend-neutral and reused across Ram, File and Postgres, which keeps one contract suite over all three cheap.
- The Smarts classes are where the design rules' exception for extensions is spent.
