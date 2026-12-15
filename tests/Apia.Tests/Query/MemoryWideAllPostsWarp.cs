using Apia.Memory.Scope;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> reading the whole memory, narrowed by the scope of posts.</summary>
public sealed class MemoryWideAllPostsWarp(IMemory memory) : AggregateWarpEnvelope<AllPostsQuery.Terms, Post>(
    (_, _, scopes) =>
        memory.Entities<Post>()
            .Matching(
                new IsInScope<Post>(scopes)
                    .Statement()
            )
);
