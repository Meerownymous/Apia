using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Envelope for ProjectionQuery
/// </summary>
public abstract class ProjectionQueryEnvelope<T> : IProjectionQuery<T>
{
    private readonly Func<IRecall, Task<T>> inner;

    /// <summary>The query that answers as the given lambda does.</summary>
    public ProjectionQueryEnvelope(Func<IRecall, Task<T>> inner) => this.inner = inner;

    /// <summary>The query that answers as the one given.</summary>
    public ProjectionQueryEnvelope(IProjectionQuery<T> inner) : this(inner.Result) { }

    public async Task<T> Result(IRecall recall) => await inner(recall);
}
