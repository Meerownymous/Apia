using System.Data;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class CommitSmartsTests
{
    [Fact]
    public async Task Commit_WritesWhatTheWorkSaves()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = NewPost("stored");
        _ = await memory.Commit(branch => branch.Save(post));

        Assert.Equal(
            post,
            await memory.Entities<Post>()
                .EntityOrThrow(post.PostId)
        );
    }

    [Fact]
    public async Task Commit_GivesTheResultOfTheWork()
    {
        var post = NewPost("stored");

        Assert.Equal(
            post,
            await new RamMemory(new ExampleBlueprint())
                .Commit(branch => SavedPost(branch, post))
                .Match(
                    storedPost => storedPost,
                    stale => throw new InvalidOperationException(stale.ToString())
                )
        );
    }

    [Fact]
    public async Task Commit_AnswersStale_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = await PlantedPost(memory);

        Assert.IsType<Stale>(
            (await memory.Commit(branch => OutrunChange(memory, branch, post))).Value
        );
    }

    [Fact]
    public async Task Commit_AnswersStaleForAResult_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = await PlantedPost(memory);

        Assert.IsType<Stale>(
            (await memory.Commit(async branch =>
            {
                await OutrunChange(memory, branch, post);
                return post;
            })).Value
        );
    }

    [Fact]
    public async Task Commit_WritesNothing_WhereTheWorkThrows()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = NewPost("refused");
        await Record.ExceptionAsync(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(post);
                throw new InvalidOperationException("Refused by the work.");
            })
        );

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task CommitOrThrow_WritesWhatTheWorkSaves()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = NewPost("stored");
        await memory.CommitOrThrow(branch => branch.Save(post));

        Assert.Equal(
            post,
            await memory.Entities<Post>()
                .EntityOrThrow(post.PostId)
        );
    }

    [Fact]
    public async Task CommitOrThrow_GivesTheResultOfTheWork()
    {
        var post = NewPost("stored");

        Assert.Equal(
            post,
            await new RamMemory(new ExampleBlueprint())
                .CommitOrThrow(branch => SavedPost(branch, post))
        );
    }

    [Fact]
    public async Task CommitOrThrow_Throws_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = await PlantedPost(memory);

        await Assert.ThrowsAsync<DBConcurrencyException>(() =>
            memory.CommitOrThrow(branch => OutrunChange(memory, branch, post))
        );
    }

    [Fact]
    public async Task CommitOrThrow_ThrowsForAResult_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = await PlantedPost(memory);

        await Assert.ThrowsAsync<DBConcurrencyException>(() =>
            memory.CommitOrThrow(async branch =>
            {
                await OutrunChange(memory, branch, post);
                return post;
            })
        );
    }

    /// <summary>A change of the post on the branch, which another branch outruns.</summary>
    private static async Task OutrunChange(IMemory memory, IBranch branch, Post post)
    {
        var readPost = await branch.Entities<Post>()
            .EntityOrThrow(post.PostId);
        await branch.Save(readPost with { Content = "slower" });
        await memory.CommitOrThrow(fasterBranch => fasterBranch.Save(post with { Content = "faster" }));
    }

    /// <summary>The post, saved to the branch.</summary>
    private static async Task<Post> SavedPost(IBranch branch, Post post)
    {
        await branch.Save(post);
        return post;
    }

    /// <summary>A post that the memory holds.</summary>
    private static async Task<Post> PlantedPost(IMemory memory)
    {
        var post = NewPost("first");
        await memory.CommitOrThrow(branch => branch.Save(post));
        return post;
    }

    private static Post NewPost(string content) =>
        new(Guid.NewGuid(), Guid.NewGuid(), content, 0, DateTime.UnixEpoch);
}
