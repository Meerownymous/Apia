using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory.Scope;

/// <summary>The given recall within the scopes, where a warp answers within them too.</summary>
public sealed class ScopedRecall(IRecall inner, IScopes scopes) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        inner.Aggregate(
            new ScopedAggregateQuery<T>(query, scopes)
        );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        inner.Projection(
            new ScopedProjectionQuery<T>(query, scopes)
        );

    public IEntities<T> Entities<T>() =>
        // Every scoped read passes here, and a Match would make two functions for each.
#pragma warning disable STRICT1022
        scopes.Scope<T>() is { Value: IScope<T> scope }
#pragma warning restore STRICT1022
            ? new ScopedEntities<T>(inner.Entities<T>(), scope)
            : inner.Entities<T>();
}
