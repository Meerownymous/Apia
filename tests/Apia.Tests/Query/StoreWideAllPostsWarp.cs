using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> reading the whole memory, narrowed by the condition.</summary>
public sealed class StoreWideAllPostsWarp(IMemory memory) : AggregateWarpEnvelope<AllPostsQuery.Terms, Post>(
    (_, _, condition) =>
        memory.Matching<Post>(
            condition.Statement()
        ),
    _ => false
);
