using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AuthorPopularityQuery"/> answering the given likes.</summary>
public sealed class GivenAuthorPopularityWarp(int likes)
    : ProjectionWarpEnvelope<AuthorPopularityQuery.Terms, AuthorPopularity>(
        (terms, _, scopes) =>
        {
            // It stands for a statement over posts, so it asks their scope.
            new IsInScope<Post>(scopes)
                .Statement();
            return Task.FromResult(
                new AuthorPopularity(terms.AuthorId, likes)
            );
        }
    );
