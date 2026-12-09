using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Scope;

/// <summary>What a memory gives back within the scopes for one filter value, answering with the warps handed to it as far as the scopes let them.</summary>
public sealed class ScopedRecall<TFilter>(
    IRecall inner,
    IWarps warps,
    IScopes<TFilter> scopes,
    TFilter filter
)
    : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        new ScopedWarps<TFilter>(warps, scopes, filter)
            .Results(
                query,
                this,
                new ScopeConditions<TFilter>(scopes, filter)
            )
            .Match(
                results => results,
                _ => query.Results(this)
            );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        new ScopedWarps<TFilter>(warps, scopes, filter)
            .Result(query, this)
            .Match(
                result => result,
                _ => query.Result(this)
            );

    public IEntities<T> Entities<T>() =>
        scopes.Scope<T>()
            .Match<IEntities<T>>(
                scope => new ScopedEntities<T, TFilter>(inner.Entities<T>(), scope, filter),
                _ => inner.Entities<T>()
            );
}
