namespace Apia.Memory.Scope;

/// <summary>Scope of one entity, picked from the given scopes.</summary>
// If no scope covers the entity, everyone may read it and no one may change it.
public sealed class EntityScope<T>(IScopes scopes)
    : ScopeEnvelope<T>(
        entity =>
            scopes.Scope<T>()
                .Match(scope => scope.CanRead(entity), _ => true),
        entity =>
            scopes.Scope<T>()
                .Match(scope => scope.CanWrite(entity), _ => false),
        entity =>
            scopes.Scope<T>()
                .Match(scope => scope.CanDelete(entity), _ => false),
        () =>
            scopes.Scope<T>()
                .Match(scope => scope.Condition(), _ => new AllIncluded(typeof(T)))
    );
