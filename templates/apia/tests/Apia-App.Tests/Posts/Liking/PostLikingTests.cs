using Apia;
using Apia.Memory.Branch;
using Apia.Ram;
using Apia_App.Likes.CountByPost;
using Apia_App.Posts;
using Apia_App.Posts.Liking;
using Replycate;
using Xunit;

namespace Apia_App.Tests.Posts.Liking;

public sealed class PostLikingTests
{
    [Fact]
    public async Task Run_SavesTheLike()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "Hello");
        var memory = new RamMemory(new ApplicationBlueprint());
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        await new PostLiking(memory.Memorizing())
            .Run(new(Guid.NewGuid(), post.PostId));
        Assert.Equal(
            1,
            await new LikeCountByPost(memory.Recall())
                .Run(new(post.PostId))
        );
    }

    [Fact]
    public async Task Run_SavesOneLikeForEachReader()
    {
        var adaId = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "Hello");
        var memory = new RamMemory(new ApplicationBlueprint());
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        var liking = new PostLiking(memory.Memorizing());
        await liking.Run(new(adaId, post.PostId));
        await liking.Run(new(adaId, post.PostId));
        Assert.Equal(
            1,
            await new LikeCountByPost(memory.Recall())
                .Run(new(post.PostId))
        );
    }

    [Fact]
    public async Task Run_RefusesAPostThatNobodyWrote() =>
        Assert.True(
            await new PostLiking(
                new RamMemory(new ApplicationBlueprint())
                    .Memorizing()
            ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchPost => true, _ => false)
        );

    [Fact]
    public async Task Run_SaysWhatChanged_WhenThePostIsDeletedMeanwhile()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "Hello");
        var memory = new RamMemory(new ApplicationBlueprint());
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        Assert.Equal<object>(
            new Conflict("The post or your like changed in the meantime. Try again."),
            (
                await new PostLiking(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () => AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(post.PostId)))
                    )
                ).Run(new(Guid.NewGuid(), post.PostId))
            ).Value
        );
    }

    [Fact]
    public async Task Run_SavesTheLikesOfTwoReadersAtOnce()
    {
        var adaId = Guid.NewGuid();
        var bobId = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "Hello");
        var memory = new RamMemory(new ApplicationBlueprint());
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        await new PostLiking(
            new CommitDelayingMemorizing(
                memory.Memorizing(),
                () =>
                    new PostLiking(memory.Memorizing())
                        .Run(new(bobId, post.PostId))
            )
        ).Run(new(adaId, post.PostId));
        Assert.Equal(
            2,
            await new LikeCountByPost(memory.Recall())
                .Run(new(post.PostId))
        );
    }
}
