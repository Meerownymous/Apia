using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> that gives those of its fixed posts which are in the scope.</summary>
public sealed class GivenAllPostsWarp(params Post[] posts) : AggregateWarpEnvelope<AllPostsQuery.Terms, Post>(
    (_, _, scopes) =>
        posts.Where(
            new IsInScope<Post>(scopes)
                .Statement()
                .Compile()
        ).ToAsyncEnumerable()
);
