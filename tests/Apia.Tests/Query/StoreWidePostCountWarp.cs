using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> counting the author's posts in the whole memory.</summary>
public sealed class StoreWidePostCountWarp(IMemory memory) : PostCountQuery.WarpEnvelope(
    async (authorId, _) =>
        await memory.Matching<Post>(post => post.AuthorId == authorId)
            .CountAsync(),
    scopes => scopes.Covers<Post>()
);
