using Apia.Memory;
using OneOf;

namespace Apia.Query;

/// <summary>An empty collection of overrides, where every query answers itself. The root a composition extends with <c>With</c>.</summary>
public sealed class EmptyOverrides : IOverrides
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IMemory memory)
        => new None();

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IMemory memory)
        => new None();
}
