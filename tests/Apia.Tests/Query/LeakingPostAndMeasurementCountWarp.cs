using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostAndMeasurementCountQuery"/> answering zero, which bypasses a scope of
/// measurements unsaid.
/// </summary>
public sealed class LeakingPostAndMeasurementCountWarp() : ProjectionWarpEnvelope<PostAndMeasurementCountQuery.Terms, int>(
    (_, _) => Task.FromResult(0),
    scopes => scopes.Covers<Post>()
);
