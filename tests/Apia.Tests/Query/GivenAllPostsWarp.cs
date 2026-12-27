using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="AllPostsQuery"/> that gives fixed posts, but only those in the scope.</summary>
public sealed class GivenAllPostsWarp(params Post[] posts) : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(
    (_, _, scopes) =>
        posts.Where(
            new IsInScope<Post>(scopes)
                .Statement()
                .Compile()
        ).ToAsyncEnumerable()
);
