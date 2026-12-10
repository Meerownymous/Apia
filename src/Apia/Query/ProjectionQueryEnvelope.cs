using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Envelope for ProjectionQuery
/// </summary>
public abstract class ProjectionQueryEnvelope<T>(Func<IRecall, Task<T>> inner) : IProjectionQuery<T>
{
    /// <summary>The query that answers as the one given.</summary>
    public ProjectionQueryEnvelope(IProjectionQuery<T> inner) : this(inner.Result) { }

    public async Task<T> Result(IRecall recall) => await inner(recall);
}
