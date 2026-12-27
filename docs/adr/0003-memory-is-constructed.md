# Memory is constructed

Amended by [ADR-0033](0033-a-memory-is-composed-of-blueprints.md): a memory takes blueprints where it took identities.

Amended by [ADR-0087](0087-a-collection-starts-with-what-it-holds.md): the collections are joined, and `With` is gone.

## Decision

A constructor builds a memory in one step. It takes two immutable collections: the identities of the stored entities
and the warps, a backend's own answers to queries. The collections grow through the decorators `IdentitiesWith`,
`WarpsWithAggregate` and `WarpsWithProjection`. Each has a `With` extension on `IdentitySmarts` or
`WarpSmarts`. Scopes are listed flat
([ADR-0070](0070-a-bundle-lists-its-scopes-flat.md)).

## Why

A generic `With` method has the constraint that ties a query to its result. So the build checks every warp. A
constructor has no place for that constraint.

## Consequences

- Identities are the same for Ram, File and Postgres. One contract suite over all three stays cheap.
- The Smarts classes use the exception the design rules make for extensions.
- Identities also come as a list, one per entity
  ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
