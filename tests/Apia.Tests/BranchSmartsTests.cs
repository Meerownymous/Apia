using System.Data;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class BranchSmartsTests
{
    [Fact]
    public async Task CommitOrThrow_WritesWhatIsStaged()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = NewPost("stored");
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.CommitOrThrow();

        Assert.Equal(
            post,
            await memory.Entities<Post>()
                .EntityOrThrow(post.PostId)
        );
    }

    [Fact]
    public async Task CommitOrThrow_NamesTheEntityThatChangedMeanwhile()
    {
        var post = NewPost("first");
        var branch = await OutrunBranch(
            new RamMemory(new ExampleBlueprint()),
            post
        );

        Assert.Contains(
            $"Post {post.PostId}",
            (await Assert.ThrowsAsync<DBConcurrencyException>(() => branch.CommitOrThrow())).Message
        );
    }

    [Fact]
    public async Task CommitOrThrow_WritesNothing_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = NewPost("first");
        var branch = await OutrunBranch(memory, post);
        await Record.ExceptionAsync(() => branch.CommitOrThrow());

        Assert.Equal(
            post with { Content = "faster" },
            await memory.Entities<Post>()
                .EntityOrThrow(post.PostId)
        );
    }

    /// <summary>A branch that read and saved the post, which another branch has changed since.</summary>
    private static async Task<IBranch> OutrunBranch(IMemory memory, Post post)
    {
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(post);
        await plantingBranch.Commit();
        var branch = memory.NewBranch();
        var readPost = await branch.Entities<Post>()
            .EntityOrThrow(post.PostId);
        await branch.Save(readPost with { Content = "slower" });
        var fasterBranch = memory.NewBranch();
        await fasterBranch.Save(post with { Content = "faster" });
        await fasterBranch.Commit();
        return branch;
    }

    private static Post NewPost(string content) =>
        new(Guid.NewGuid(), Guid.NewGuid(), content, 0, DateTime.UnixEpoch);
}
