using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Memory;
using OneOf;

namespace Apia.Query;

/// <summary>Warps that answer as the ones given.</summary>
public abstract class WarpsEnvelope(IWarps inner) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) => inner.Results<T>(query, recall, condition);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) => inner.Result<T>(query, recall);

    public IWarps WarpsWithin(IScopes scopes) => inner.WarpsWithin(scopes);
}
