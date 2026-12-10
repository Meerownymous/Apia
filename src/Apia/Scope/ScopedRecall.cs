using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Scope;

/// <summary>What a memory gives back within the scopes, answering with the warps handed to it as far as the scopes let them.</summary>
public sealed class ScopedRecall(
    IRecall inner,
    IWarps warps,
    IScopes scopes
)
    : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        new ScopedWarps(warps, scopes)
            .Results(
                query,
                this,
                new ScopeConditions(scopes)
            )
            .Match(
                results => results,
                _ => query.Results(this)
            );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        new ScopedWarps(warps, scopes)
            .Result(query, this)
            .Match(
                result => result,
                _ => query.Result(this)
            );

    public IEntities<T> Entities<T>() =>
        scopes.Scope<T>()
            .Match<IEntities<T>>(
                scope => new ScopedEntities<T>(inner.Entities<T>(), scope),
                _ => inner.Entities<T>()
            );
}
