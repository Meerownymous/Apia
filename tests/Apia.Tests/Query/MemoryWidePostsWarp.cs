using Apia.Memory.Scope;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// Warp of <see cref="AllPostsQuery"/> that reads the whole memory and applies the scope of posts itself.
/// </summary>
public sealed class MemoryWidePostsWarp(IMemory memory) : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(
    (_, _, scopes) =>
        memory.Entities<Post>()
            .Matching(
                new IsInScope<Post>(scopes)
                    .Statement()
            )
);
