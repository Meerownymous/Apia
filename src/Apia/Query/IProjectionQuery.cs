using Apia.Memory;

namespace Apia.Query;

/// <summary>A question with exactly one answer, which it finds itself in a recall.</summary>
public interface IProjectionQuery<T>
{
    /// <summary>The result of this query, read through the given recall.</summary>
    Task<T> Result(IRecall recall);
}
