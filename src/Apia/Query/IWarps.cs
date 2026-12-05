using Apia.Memory;
using OneOf;

namespace Apia.Query;

/// <summary>The backend-specific query implementations a memory was composed with.</summary>
public interface IWarps
{
    /// <summary>The results a warp produces for the given aggregate query, or <see cref="None"/> where none was given.</summary>
    OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall);

    /// <summary>The result a warp produces for the given projection query, or <see cref="None"/> where none was given.</summary>
    OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall);
}
