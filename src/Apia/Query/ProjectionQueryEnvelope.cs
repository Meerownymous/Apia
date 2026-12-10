using Apia.Memory;

namespace Apia.Query;

/// <summary>A projection query that answers as the given function does.</summary>
public abstract class ProjectionQueryEnvelope<T>(Func<IRecall, Task<T>> inner) : IProjectionQuery<T>
{
    /// <summary>The query that answers as the one given.</summary>
    public ProjectionQueryEnvelope(IProjectionQuery<T> inner) : this(inner.Result) { }

    public async Task<T> Result(IRecall recall) => await inner(recall);
}
