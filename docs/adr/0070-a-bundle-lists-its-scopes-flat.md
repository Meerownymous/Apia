# A bundle lists its scopes flat

## Decision

A scope class is an `IScopes` that covers one entity: `AuthorScopes : ScopesEnvelope(new EntityScopes<Post>(…))`. A
bundle lists them flat: `ScopesEnvelope(new AuthorScopes(userId), new CommenterScopes(userId))`. `JoinedScopes` makes one
of the list, and the first that covers an entity decides. A scope given for a blob comes ahead of the one the blob takes
from its details, wherever it stands.

## Why

We want to read a bundle as a list of its scopes. `new EmptyScopes().With(…).With(…)` hid the list behind a chain.

## Consequences

- `ScopesWith` and `ScopeSmarts` are gone, and `OwnerScope` and `FollowerScope` became `OwnerScopes` and
  `FollowerScopes`.
- `ChangeForbiddingScopes` forbids every change of the scopes it is given.
- `EntityScope<T>(scopes)` gives the scope of one entity where a test asks `CanRead`.

## Rejected

- `IScope<T> : IScopes`: an interface stands alone.
- `new AuthorScope(id).AsScopes()` for each scope: every line would say the same twice.
