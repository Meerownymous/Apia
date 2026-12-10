using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Memory.Scope;

/// <summary>
/// The condition the scopes state for entities of type T, one that every entity meets where no scope covers the type
/// or its scope answers <see cref="IScope{T}.Includes"/> alone.
/// </summary>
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
