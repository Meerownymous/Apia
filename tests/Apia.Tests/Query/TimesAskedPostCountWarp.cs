using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering the number of times it has been asked, noting each ask in the given list.</summary>
public sealed class TimesAskedPostCountWarp(List<int> askings) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _, scopes) =>
    {
        // It stands for a statement over posts, so it asks their scope.
        new IsInScope<Post>(scopes)
            .Statement();
        askings.Add(askings.Count + 1);
        return Task.FromResult(askings.Count);
    }
);
