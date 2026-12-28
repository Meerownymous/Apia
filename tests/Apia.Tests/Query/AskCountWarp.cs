using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="PostCountQuery"/> that gives how often it was asked.</summary>
public sealed class AskCountWarp(List<int> askings) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _, scopes) =>
    {
        new IsInScope<Post>(scopes)
            .Statement();
        askings.Add(askings.Count + 1);
        return Task.FromResult(askings.Count);
    }
);
