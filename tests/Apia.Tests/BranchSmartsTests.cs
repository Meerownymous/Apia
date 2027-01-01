using Apia.Ram;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Planting;
using Xunit;

namespace Apia.Tests;

public sealed class BranchSmartsTests
{
    [Fact]
    public async Task CommitOr_WritesWhatIsStaged()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);
        var branch = memory.NewBranch();
        await branch.Save(post);
        _ = await branch.CommitOr("overtaken");

        Assert.Equal(
            post,
            await AssertMemory.Finds(() =>
                memory.Entities<Post>()
                    .Entity(post.PostId)
            )
        );
    }

    [Fact]
    public async Task CommitOr_GivesTheAnswer_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);

        Assert.Equal(
            "overtaken",
            await branch.CommitOr("overtaken")
                .Match(_ => "written", answer => answer)
        );
    }

    [Fact]
    public async Task CommitOr_WritesNothing_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);
        _ = await branch.CommitOr("overtaken");

        Assert.Equal(
            post with { Content = "faster" },
            await AssertMemory.Finds(() =>
                memory.Entities<Post>()
                    .Entity(post.PostId)
            )
        );
    }
}
