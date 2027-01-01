using Apia.Ram;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Planting;
using Xunit;
using Xunit.Sdk;

namespace Apia.Tests;

public sealed class AssertBranchTests
{
    [Fact]
    public async Task Commits_NamesTheEntityThatChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);

        Assert.Contains(
            $"Post {post.PostId}",
            (await Assert.ThrowsAsync<FailException>(() => AssertBranch.Commits(() => branch.Commit()))).Message
        );
    }

    [Fact]
    public async Task Finds_NamesTheIdThatHoldsNothing()
    {
        var id = Guid.NewGuid();
        var posts = new RamMemory(new ExampleBlueprint())
            .NewBranch()
            .Entities<Post>();

        Assert.Equal(
            $"There is no Post with the id {id}.",
            (await Assert.ThrowsAsync<FailException>(() => AssertBranch.Finds(() => posts.Entity(id)))).Message
        );
    }
}
