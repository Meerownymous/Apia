using Apia.Memory;
using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A warp to <see cref="PostCountQuery"/> answering zero and naming none of the posts its statement stands in for counting.</summary>
public sealed class UnlistedPostCount : IProjectionWarp<PostCountQuery, int>
{
    public IEnumerable<Type> ReadTypes() => [];

    public Task<int> Result(PostCountQuery query, IRecall recall) => Task.FromResult(0);
}
