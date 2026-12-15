using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> answering the given post where its scope includes it.</summary>
public sealed class GivenAllPostsWarp(Post post) : AggregateWarpEnvelope<AllPostsQuery.Terms, Post>(
    (_, _, scopes) =>
        new[] { post }
            .Where(
                new IsInScope<Post>(scopes)
                    .Statement()
                    .Compile()
            ).ToAsyncEnumerable()
);
