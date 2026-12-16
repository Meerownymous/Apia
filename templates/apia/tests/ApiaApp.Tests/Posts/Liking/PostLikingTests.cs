using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Ram;
using ApiaApp.Posts;
using ApiaApp.Posts.Liking;
using Xunit;

namespace ApiaApp.Tests.Posts.Liking;

public sealed class PostLikingTests
{
    [Fact]
    public async Task Run_SavesTheLike()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "Hello");
        var memory = await MemoryWith(post);
        Assert.True(
            await new PostLiking(memory.Memorizing())
                .Run(new(Guid.NewGuid(), post.PostId))
                .Match(like => true, _ => false, stale => false)
        );
    }

    [Fact]
    public async Task Run_RefusesAPostThatNobodyWrote() =>
        Assert.True(
            await new PostLiking(
                new RamMemory(new ApiaAppBlueprint()).Memorizing()
            ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
            .Match(like => false, _ => true, stale => false)
        );

    [Fact]
    public async Task Run_SavesTheLikesOfTwoReadersAtOnce()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "Hello");
        var memory = await MemoryWith(post);
        Assert.True(
            await new PostLiking(
                // Bob's like runs whole between the reads and the commit of Ada's.
                new CommitDelayingMemorizing(
                    memory.Memorizing(),
                    () =>
                        new PostLiking(memory.Memorizing())
                            .Run(new(Guid.NewGuid(), post.PostId))
                )
            ).Run(new(Guid.NewGuid(), post.PostId))
            .Match(like => true, _ => false, stale => false)
        );
    }

    /// <summary>A memory that holds the post.</summary>
    private static async Task<IMemory> MemoryWith(Post post)
    {
        var memory = new RamMemory(new ApiaAppBlueprint());
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();
        return memory;
    }
}
