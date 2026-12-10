using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp to <see cref="PostAndMeasurementCountQuery"/> answering zero and naming posts alone, leaving out the measurements the query it asks counts.</summary>
public sealed class PostListedMeasurementCount : IProjectionWarp<PostAndMeasurementCountQuery, int>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public Task<int> Result(PostAndMeasurementCountQuery query, IRecall recall) => Task.FromResult(0);
}
