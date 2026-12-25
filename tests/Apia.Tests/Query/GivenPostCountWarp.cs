using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> that always gives the same count.</summary>
public sealed class GivenPostCountWarp(int count) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _, scopes) =>
    {
        // It stands for a statement that reads posts, so it asks for their scope.
        new IsInScope<Post>(scopes)
            .Statement();
        return Task.FromResult(count);
    }
);
