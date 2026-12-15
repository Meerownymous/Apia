using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostAndMeasurementCountQuery"/> answering zero, which asks the scope of posts and leaves
/// measurements out.
/// </summary>
public sealed class LeakingPostAndMeasurementCountWarp() : ProjectionWarpEnvelope<PostAndMeasurementCountQuery.Terms, int>(
    (_, _, scopes) =>
    {
        new IsInScope<Post>(scopes)
            .Statement();
        return Task.FromResult(0);
    }
);
