using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostAndMeasurementCountQuery"/> answering zero, which bypasses a scope of
/// measurements unsaid.
/// </summary>
public sealed class LeakingPostAndMeasurementCountWarp : IProjectionWarp<PostAndMeasurementCountQuery, int>
{
    public bool Bypasses(IScopes scopes) => scopes.Covers<Post>();

    public Task<int> Result(PostAndMeasurementCountQuery query, IRecall recall) => Task.FromResult(0);
}
