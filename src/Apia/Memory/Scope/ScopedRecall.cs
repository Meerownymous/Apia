using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory.Scope;

/// <summary>Recall that reads only what the scopes include, even through its warps.</summary>
// A scope decides about an entity. A staged change is none, so every scope leaves it visible.
public sealed class ScopedRecall(IRecall inner, IScopes scopes) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        inner.Aggregate(new ScopedAggregateQuery<T>(query, scopes));

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        inner.Projection(new ScopedProjectionQuery<T>(query, scopes));

    public IEntities<T> Entities<T>() =>
        typeof(T) != typeof(Changed) && scopes.Scope<T>() is { Value: IScope<T> scope }
            ? new ScopedEntities<T>(inner.Entities<T>(), scope)
            : inner.Entities<T>();
}
