using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Limit the scopes put on one entity.</summary>
// No limit if no scope covers the entity.
public sealed class ScopeNarrowing<T>(IScopes scopes) : INarrowing<T>
{
    public OneOf<ICondition<T>, AllIncluded> Condition() =>
        new EntityScope<T>(scopes)
            .Condition()
            .Match(
                condition => OneOf<ICondition<T>, AllIncluded>.FromT0(condition),
                allIncluded => allIncluded,
                _ => OneOf<ICondition<T>, AllIncluded>.FromT0(new AlwaysFalse<T>()),
                _ => new AllIncluded(typeof(T))
            );
}
