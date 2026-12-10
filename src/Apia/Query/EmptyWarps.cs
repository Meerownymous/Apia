using Apia.Memory;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Query;

/// <summary>
/// Warps holding nothing yet, so every query answers itself: the start of every composition, extended with
/// <c>With</c>.
/// </summary>
public sealed class EmptyWarps : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        new None(query.GetType());

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        new None(query.GetType());

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query) =>
        new None(query.GetType());

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query) =>
        new None(query.GetType());
}
