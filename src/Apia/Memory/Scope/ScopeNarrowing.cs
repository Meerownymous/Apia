using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The limit that the scopes put on one entity.</summary>
// If no scope covers the entity, there is no limit.
public sealed class ScopeNarrowing<T>(IScopes scopes) : INarrowing<T>
{
    public OneOf<ICondition<T>, AllIncluded> Condition() =>
        new EntityScope<T>(scopes)
            .Condition()
            .Match(
                // C# does not convert an interface to a union by itself, so FromT0 does it.
                condition => OneOf<ICondition<T>, AllIncluded>.FromT0(condition),
                allIncluded => allIncluded,
                _ => OneOf<ICondition<T>, AllIncluded>.FromT0(new AlwaysFalse<T>()),
                // If the scope has no condition, the query answers in place of the warp (ScopedWarps), so nothing is
                // narrowed here.
                _ => new AllIncluded(typeof(T))
            );
}
