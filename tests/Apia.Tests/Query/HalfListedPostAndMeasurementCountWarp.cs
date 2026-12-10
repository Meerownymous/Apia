using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostAndMeasurementCountQuery"/> answering zero and naming posts alone, the measurements left
/// out.
/// </summary>
public sealed class HalfListedPostAndMeasurementCountWarp : IProjectionWarp<PostAndMeasurementCountQuery, int>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public Task<int> Result(PostAndMeasurementCountQuery query, IRecall recall) => Task.FromResult(0);
}
