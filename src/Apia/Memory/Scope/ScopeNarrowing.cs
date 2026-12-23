using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The narrowing of an entity by its scope, which includes every entity where no scope covers it.</summary>
public sealed class ScopeNarrowing<T>(IScopes scopes) : INarrowing<T>
{
    public OneOf<ICondition<T>, AllIncluded> Condition() =>
        new EntityScope<T>(scopes)
            .Condition()
            .Match(
                // A condition is an interface, which becomes a union only through FromT0.
                condition => OneOf<ICondition<T>, AllIncluded>.FromT0(condition),
                allIncluded => allIncluded,
                _ => OneOf<ICondition<T>, AllIncluded>.FromT0(new AlwaysFalse<T>()),
                // The query answers in place of a warp here (ScopedWarps), so nothing is narrowed.
                _ => new AllIncluded(typeof(T))
            );
}
