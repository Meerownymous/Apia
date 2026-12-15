using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering the given count.</summary>
public sealed class GivenPostCountWarp(int count) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _, scopes) =>
    {
        // It stands for a statement over posts, so it asks their scope.
        new IsInScope<Post>(scopes)
            .Statement();
        return Task.FromResult(count);
    }
);
