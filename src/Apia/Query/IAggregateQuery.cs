using Apia.Memory;

namespace Apia.Query;

/// <summary>A question with many answers, which it finds itself in a recall.</summary>
public interface IAggregateQuery<T>
{
    /// <summary>The results of this query, read through the given recall.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);
}
