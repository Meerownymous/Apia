# A memory is built by its constructor

Amended by [ADR-0033](0033-a-memory-is-composed-of-blueprints.md): a memory takes blueprints instead of identities.

Amended by [ADR-0087](0087-a-collection-starts-with-what-it-holds.md): the collections are joined, and `With` is gone.

## Decision

A constructor builds a memory in one step. It takes two immutable collections: the identities of the stored entities,
and the warps, which are a backend's own answers to queries. You extend the collections with the decorators
`IdentitiesWith`, `WarpsWithAggregate` and `WarpsWithProjection`. Each has a `With` extension on `IdentitySmarts` or
`WarpSmarts`. Scopes are listed flat ([ADR-0070](0070-a-bundle-lists-its-scopes-flat.md)).

## Why

A generic `With` method has a constraint that ties a query to its result, so the compiler checks every warp. A
constructor can't have such a constraint.

## Consequences

- Identities are the same for Ram, File and Postgres. So it stays cheap to run one contract suite over all three.
- The Smarts classes use the exception that the design rules make for extensions.
- You can also pass identities as a list, one per entity
  ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
