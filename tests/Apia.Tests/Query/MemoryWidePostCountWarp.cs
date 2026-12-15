using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> counting the author's posts in the whole memory, narrowed by the scope of posts.</summary>
public sealed class MemoryWidePostCountWarp(IMemory memory) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, _, scopes) =>
        await memory.Entities<Post>()
            .Matching(
                new IsInScope<Post>(scopes)
                    .Statement()
            ).CountAsync(post => post.AuthorId == terms.AuthorId)
);
