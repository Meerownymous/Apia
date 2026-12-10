using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Scope;

/// <summary>The condition the scopes state for entities of type T, admitting every entity where none covers the type or its scope leaves the rule to <see cref="IScope{T}.Includes"/>.</summary>
public sealed class IsInScope<T>(IScopes scopes)
    : ConditionEnvelope<T>(() =>
        scopes.Scope<T>()
            .Match(
                scope =>
                    scope.Condition()
                        .Match(stated => stated, _ => Unnarrowed()),
                _ => Unnarrowed()
            )
    )
{
    private static Expression<Func<T, bool>> Unnarrowed() =>
        new AlwaysTrue<T>()
            .Statement();
}
