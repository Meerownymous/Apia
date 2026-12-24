using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="LikeLevelQuery"/> answering the level of the given likes.</summary>
public sealed class GivenLikeLevelWarp(int likes) : ProjectionWarpEnvelope<LikeLevelQuery.Terms, LikeLevel>(
    (_, _, scopes) =>
    {
        // It stands for a statement over posts, so it asks their scope.
        new IsInScope<Post>(scopes)
            .Statement();
        return Task.FromResult(
            new LikeLevel(likes)
        );
    }
);
