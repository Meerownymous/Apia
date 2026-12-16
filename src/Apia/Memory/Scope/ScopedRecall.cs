using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory.Scope;

/// <summary>The given recall within the scopes, every query answering by itself.</summary>
public sealed class ScopedRecall(IRecall inner, IScopes scopes) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        inner.Aggregate(
            new RecallDecoratingAggregateQuery<T>(recall => new ScopedRecall(recall, scopes), query)
        );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        inner.Projection(
            new RecallDecoratingProjectionQuery<T>(recall => new ScopedRecall(recall, scopes), query)
        );

    public IEntities<T> Entities<T>() =>
        // Every scoped read passes here, and a Match would make two functions for each.
        scopes.Scope<T>() is { Value: IScope<T> scope }
            ? new ScopedEntities<T>(inner.Entities<T>(), scope)
            : inner.Entities<T>();
}
