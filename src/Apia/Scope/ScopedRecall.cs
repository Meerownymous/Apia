using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Scope;

/// <summary>What a memory gives back within the scopes, every query answering by itself.</summary>
public sealed class ScopedRecall(IRecall inner, IScopes scopes) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

    public IEntities<T> Entities<T>() =>
        scopes.Scope<T>()
            .Match<IEntities<T>>(
                scope => new ScopedEntities<T>(inner.Entities<T>(), scope),
                _ => inner.Entities<T>()
            );
}
