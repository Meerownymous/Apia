using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Recall that reads only what the scopes include, even through its warps.</summary>
// The scope of an incomplete blob is that of the whole one, because the scopes of an app don't know the incomplete one.
public sealed class ScopedRecall(IRecall inner, IScopes scopes) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        inner.Aggregate(new ScopedAggregateQuery<T>(query, scopes));

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        inner.Projection(new ScopedProjectionQuery<T>(query, scopes));

    public IEntities<T> Entities<T>() =>
        ScopeOf<T>() is { Value: IScope<T> scope }
            ? new ScopedEntities<T>(inner.Entities<T>(), scope)
            : inner.Entities<T>();

    private OneOf<IScope<T>, None> ScopeOf<T>() =>
        typeof(T).IsGenericType && typeof(T).GetGenericTypeDefinition() == typeof(IncompleteNewBlob<>)
            ? new EntityScopes<IncompleteNewBlob<object>>(
                blob => blob(scopes).Count > 0,
                () => new None(typeof(T))
            ).Scope<T>()
            : scopes.Scope<T>();
}
