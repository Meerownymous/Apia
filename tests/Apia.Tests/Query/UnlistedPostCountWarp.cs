using Apia.Memory;
using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering zero and naming no entities.</summary>
public sealed class UnlistedPostCountWarp : IProjectionWarp<PostCountQuery, int>
{
    public IEnumerable<Type> ReadTypes() => [];

    public Task<int> Result(PostCountQuery query, IRecall recall) => Task.FromResult(0);
}
