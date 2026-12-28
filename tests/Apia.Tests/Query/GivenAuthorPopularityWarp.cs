using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="AuthorPopularityQuery"/> that always gives the same number of likes.</summary>
public sealed class GivenAuthorPopularityWarp(int likes)
    : ProjectionWarpEnvelope<AuthorPopularityQuery.Terms, AuthorPopularity>(
        (terms, _, scopes) =>
        {
            new IsInScope<Post>(scopes)
                .Statement();
            return Task.FromResult(new AuthorPopularity(terms.AuthorId, likes));
        }
    );
