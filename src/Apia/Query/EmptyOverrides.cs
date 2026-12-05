using Apia.Memory;
using OneOf;

namespace Apia.Query;

/// <summary>Overrides holding nothing yet, so every query answers itself; the root a composition extends with <c>With</c>.</summary>
public sealed class EmptyOverrides : IOverrides
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall)
        => new None();

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall)
        => new None();
}
