using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Foreign;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="LikeLevelQuery"/> that always gives the level of the same number of likes.</summary>
public sealed class GivenLikeLevelWarp(int likes) : ProjectionWarpEnvelope<NoTerms<LikeLevelQuery>, LikeLevel>(
    (_, _, scopes) =>
    {
        // It stands for a statement that reads posts, so it asks for their scope.
        new IsInScope<Post>(scopes)
            .Statement();
        return Task.FromResult(new LikeLevel(likes));
    }
);
