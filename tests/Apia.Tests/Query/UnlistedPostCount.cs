using Apia.Memory;
using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A warp to <see cref="PostCount"/> answering zero and naming none of the posts its statement stands in for counting.</summary>
public sealed class UnlistedPostCount : IProjectionWarp<PostCount, int>
{
    public IEnumerable<Type> ReadTypes() => [];

    public Task<int> Result(PostCount query, IRecall recall) => Task.FromResult(0);
}
