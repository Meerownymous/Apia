using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Warps that answer no query.</summary>
public sealed class EmptyWarps : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        new None(query.GetType());

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        new None(query.GetType());

    public bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes) => false;

    public bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes) => false;
}
