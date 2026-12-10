using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The given scopes combined with the rule for one more entity type.</summary>
public sealed class ScopesWith<TEntity>(IScopes inner, IScope<TEntity> scope)
    : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() =>
        scope is IScope<T> given
            ? OneOf<IScope<T>, None>.FromT0(given)
            : inner.Scope<T>();

    public bool Covers(Type entityType) => entityType == typeof(TEntity) || inner.Covers(entityType);
}
