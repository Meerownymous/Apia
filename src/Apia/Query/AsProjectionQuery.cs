using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Lambda as ProjectionQuery.
/// </summary>
public sealed class AsProjectionQuery<T>(Func<IRecall, Task<T>> inner) : IProjectionQuery<T>
{
    public Task<T> Result(IRecall recall) => inner(recall);
}
