using System.Linq.Expressions;
using Apia.Memory.Vault;

namespace Apia.Scope;

/// <summary>The condition a scope states for one filter value, admitting every entity where the scope leaves its rule to <see cref="IScope{T,TFilter}.Includes"/>.</summary>
public sealed class ScopeCondition<T, TFilter>(IScope<T, TFilter> scope, TFilter filter) : ICondition<T>
{
    public Expression<Func<T, bool>> Statement() =>
        scope.Condition(filter)
            .Match(
                stated => stated,
                _ =>
                    new EveryEntity<T>()
                        .Statement()
            );
}
