using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="PostCountQuery"/> that always gives the same count.</summary>
public sealed class GivenPostCountWarp(int count) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _, scopes) =>
    {
        new IsInScope<Post>(scopes)
            .Statement();
        return Task.FromResult(count);
    }
);
