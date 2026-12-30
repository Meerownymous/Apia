using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// Faulty warp of <see cref="TotalCountQuery"/> that asks for the scope of posts, but not for the scope of measurements.
/// </summary>
public sealed class LeakingTotalCountWarp() : ProjectionWarpEnvelope<NoTerms<TotalCountQuery>, int>(
    (_, _, scopes) =>
    {
        new IsInScope<Post>(scopes)
            .Statement();
        return Task.FromResult(0);
    }
);
