using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Envelope for ProjectionQuery
/// </summary>
public abstract class ProjectionQueryEnvelope<T> : IProjectionQuery<T>
{
    private readonly IProjectionQuery<T> inner;

    /// <summary>The query that answers as the one given.</summary>
    public ProjectionQueryEnvelope(IProjectionQuery<T> inner) => this.inner = inner;

    public Task<T> Result(IRecall recall) => inner.Result(recall);
}
