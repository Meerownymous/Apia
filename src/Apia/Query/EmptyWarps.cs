using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Warps that answer no query.</summary>
public sealed class EmptyWarps : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        // A query has no name but that of its class.
#pragma warning disable STRICT1022
        new None(query.GetType());
#pragma warning restore STRICT1022

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        // A query has no name but that of its class.
#pragma warning disable STRICT1022
        new None(query.GetType());
#pragma warning restore STRICT1022
}
