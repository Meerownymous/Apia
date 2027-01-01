using Apia.Test.Shared.Planting;
using Apia.Tests.Planting;
using System.Data;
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
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);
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
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        var memory = new RamMemory(new ExampleBlueprint());
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);

        Assert.Contains(
            $"Post {post.PostId}",
            (await Assert.ThrowsAsync<DBConcurrencyException>(() => branch.CommitOrThrow())).Message
        );
    }

    [Fact]
    public async Task CommitOrThrow_WritesNothing_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);
        await Record.ExceptionAsync(() => branch.CommitOrThrow());

        Assert.Equal(
            post with { Content = "faster" },
            await memory.Entities<Post>()
                .EntityOrThrow(post.PostId)
        );
    }
}
