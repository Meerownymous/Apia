using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Foreign;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="LikeLevelQuery"/> that always gives the level for the same number of likes.</summary>
public sealed class GivenLikeLevelWarp(int likes) : ProjectionWarpEnvelope<NoTerms<LikeLevelQuery>, LikeLevel>(
    (_, _, scopes) =>
    {
        new IsInScope<Post>(scopes)
            .Statement();
        return Task.FromResult(new LikeLevel(likes));
    }
);
