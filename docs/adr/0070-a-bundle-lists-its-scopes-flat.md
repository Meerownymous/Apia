# A bundle is a flat list of scopes

## Decision

A scope class is an `IScopes` that covers one entity: `AuthorScopes : ScopesEnvelope(new EntityScopes<Post>(…))`. A
bundle lists them flat: `ScopesEnvelope(new AuthorScopes(userId), new CommenterScopes(userId))`. `JoinedScopes` turns
the list into one, and the first scope that covers an entity decides. A blob normally takes its scope from its details.
A scope given for the blob itself goes first, wherever it is in the list.

## Why

We want to read a bundle as a list of its scopes. `new EmptyScopes().With(…).With(…)` hid the list behind a chain.

## Consequences

- `ScopesWith` and `ScopeSmarts` are gone. `OwnerScope` and `FollowerScope` became `OwnerScopes` and `FollowerScopes`.
- `ChangeForbiddingScopes` forbids every change to what the given scopes cover.
- `EntityScope<T>(scopes)` returns the scope of one entity, for example if a test asks `CanRead`.

## Rejected

- `IScope<T> : IScopes`: our interfaces don't inherit from each other.
- `new AuthorScope(id).AsScopes()` for each scope: every line would say the same thing twice.
