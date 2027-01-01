using System.Collections.Concurrent;
using Apia.Memory;
using Apia.Query;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="PostCountQuery"/> that stores the next of the given posts after each count.</summary>
public sealed class OvertakenPostCountWarp(
    IProjectionWarp<PostCountQuery.Terms, int> inner,
    IMemory memory,
    ConcurrentQueue<Post> overtakingPosts
)
    : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
#pragma warning disable APIA6004 // it hands its recall on to another warp
        async (terms, recall, scopes) =>
#pragma warning restore APIA6004
        {
            var count = await inner.Result(terms, recall, scopes);
            if (overtakingPosts.TryDequeue(out var post))
                await new PlantableEntity<Post>(post)
                    .Plant(memory);
            return count;
        }
    )
{
    public OvertakenPostCountWarp(IMemory memory, ConcurrentQueue<Post> overtakingPosts)
        : this(new MemoryWideCountWarp(memory), memory, overtakingPosts)
    {
    }
}
