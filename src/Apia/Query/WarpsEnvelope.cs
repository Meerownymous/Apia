using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Warps that behave as the given ones.</summary>
public abstract class WarpsEnvelope(IWarps inner) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Results(query, recall, scopes);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Result(query, recall, scopes);
}
