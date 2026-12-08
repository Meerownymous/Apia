using Apia.Memory.Entities;

namespace Apia.Scope;

/// <summary>The conditions the scopes state for one filter value, admitting every entity of a type no scope covers.</summary>
public sealed class ScopeConditions<TFilter>(IScopes<TFilter> scopes, TFilter filter) : IConditions
{
    public ICondition<T> Condition<T>() =>
        scopes.Scope<T>()
            .Match<ICondition<T>>(
                scope => new ScopeCondition<T, TFilter>(scope, filter),
                _ => new EveryEntity<T>()
            );
}
