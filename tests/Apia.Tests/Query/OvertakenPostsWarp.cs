using System.Collections.Concurrent;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="AllPostsQuery"/> that stores the next of the given posts after each read.</summary>
public sealed class OvertakenPostsWarp(
    IAggregateWarp<NoTerms<AllPostsQuery>, Post> inner,
    IMemory memory,
    ConcurrentQueue<Post> overtakingPosts
)
    : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(
#pragma warning disable APIA7003_WarpRecall // it hands its recall on to another warp
        (terms, recall, scopes) =>
#pragma warning restore APIA7003_WarpRecall
            PlantAfterReading(
                inner.Results(terms, recall, scopes),
                memory,
                overtakingPosts
            )
    )
{
    public OvertakenPostsWarp(IMemory memory, ConcurrentQueue<Post> overtakingPosts)
        : this(new MemoryWidePostsWarp(memory), memory, overtakingPosts)
    {
    }

    private static async IAsyncEnumerable<Post> PlantAfterReading(
        IAsyncEnumerable<Post> posts,
        IMemory memory,
        ConcurrentQueue<Post> overtakingPosts
    )
    {
        await foreach (var post in posts)
            yield return post;
        if (overtakingPosts.TryDequeue(out var overtakingPost))
            await new PlantableEntity<Post>(overtakingPost)
                .Plant(memory);
    }
}
