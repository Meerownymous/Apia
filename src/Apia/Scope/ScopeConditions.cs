using Apia.Memory.Entities;

namespace Apia.Scope;

/// <summary>The conditions the scopes state, admitting every entity of a type no scope covers.</summary>
public sealed class ScopeConditions(IScopes scopes) : IConditions
{
    public ICondition<T> Condition<T>() =>
        scopes.Scope<T>()
            .Match<ICondition<T>>(
                scope => new IsInScope<T>(scope),
                _ => new AlwaysTrue<T>()
            );
}
