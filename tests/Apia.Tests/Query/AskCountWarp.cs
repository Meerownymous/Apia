using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> that gives the number of times it was asked.</summary>
public sealed class AskCountWarp(List<int> askings) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _, scopes) =>
    {
        // It stands for a statement that reads posts, so it asks for their scope.
        new IsInScope<Post>(scopes)
            .Statement();
        askings.Add(askings.Count + 1);
        return Task.FromResult(askings.Count);
    }
);
